using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

namespace RobotPlanet.Core.Storage
{
    /// <summary>
    /// LocalDB/ADO.NET teostus. Rühmad ja robotid on eraldi tabelites,
    /// robot viitab rühmale välisvõtmega. Salvestamine toimub ühe tehinguna.
    /// Andmebaasis hoitakse üht maailma, seetõttu path-parameetrit ei kasutata.
    /// </summary>
    public class SqlWorldStorage : IWorldStorage
    {
        private const string CreateTablesSql = @"
IF OBJECT_ID(N'dbo.WorldInfo', N'U') IS NULL
    CREATE TABLE dbo.WorldInfo
    (
        Id         INT       NOT NULL CONSTRAINT PK_WorldInfo PRIMARY KEY
                                      CONSTRAINT CK_WorldInfo_SingleRow CHECK (Id = 1),
        Version    INT       NOT NULL,
        SavedAtUtc DATETIME2 NOT NULL
    );

IF OBJECT_ID(N'dbo.RobotGroups', N'U') IS NULL
    CREATE TABLE dbo.RobotGroups
    (
        Id   UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_RobotGroups PRIMARY KEY,
        Name NVARCHAR(200)    NOT NULL CONSTRAINT UQ_RobotGroups_Name UNIQUE
    );

IF OBJECT_ID(N'dbo.Robots', N'U') IS NULL
    CREATE TABLE dbo.Robots
    (
        Id        UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Robots PRIMARY KEY,
        RobotType NVARCHAR(50)     NOT NULL,
        Name      NVARCHAR(200)    NOT NULL,
        Energy    INT              NOT NULL
                  CONSTRAINT CK_Robots_Energy CHECK (Energy BETWEEN 0 AND 100),
        GroupId   UNIQUEIDENTIFIER NOT NULL
                  CONSTRAINT FK_Robots_RobotGroups
                  REFERENCES dbo.RobotGroups (Id)
    );";

        private readonly string connectionString;
        private readonly SemaphoreSlim initializationLock = new(1, 1);
        private bool isInitialized;

        public SqlWorldStorage(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException(
                    "Andmebaasi ühendusstring puudub.",
                    nameof(connectionString));
            }

            this.connectionString = connectionString;
        }

        public async Task SaveAsync(
            WorldDto world,
            string path,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);

            try
            {
                await EnsureDatabaseAsync(token);

                await using SqlConnection connection = new(connectionString);
                await connection.OpenAsync(token);

                await using SqlTransaction transaction =
                    (SqlTransaction)await connection.BeginTransactionAsync(token);

                try
                {
                    // Robotid enne rühmi, sest Robots.GroupId viitab rühmale.
                    await ExecuteAsync(connection, transaction,
                        "DELETE FROM dbo.Robots;", token);
                    await ExecuteAsync(connection, transaction,
                        "DELETE FROM dbo.RobotGroups;", token);
                    await ExecuteAsync(connection, transaction,
                        "DELETE FROM dbo.WorldInfo;", token);

                    await InsertWorldInfoAsync(
                        connection, transaction, world, token);

                    foreach (GroupDto group in world.Groups)
                    {
                        await InsertGroupAsync(
                            connection, transaction, group, token);
                    }

                    foreach (RobotDto robot in world.Robots)
                    {
                        await InsertRobotAsync(
                            connection, transaction, robot, token);
                    }

                    await transaction.CommitAsync(token);
                }
                catch
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    throw;
                }
            }
            catch (SqlException exception)
            {
                throw new WorldStorageException(
                    "LocalDB andmebaasi salvestamine ebaõnnestus: " +
                    exception.Message,
                    exception);
            }
        }

        public async Task<WorldDto> LoadAsync(
            string path,
            CancellationToken token = default)
        {
            try
            {
                await EnsureDatabaseAsync(token);

                await using SqlConnection connection = new(connectionString);
                await connection.OpenAsync(token);

                WorldDto world = await ReadWorldInfoAsync(connection, token);
                world.Groups = await ReadGroupsAsync(connection, token);
                world.Robots = await ReadRobotsAsync(connection, token);

                return world;
            }
            catch (SqlException exception)
            {
                throw new WorldStorageException(
                    "LocalDB andmebaasist lugemine ebaõnnestus: " +
                    exception.Message,
                    exception);
            }
        }

        /// <summary>
        /// Loob andmebaasi ja tabelid, kui neid veel pole.
        /// </summary>
        public async Task EnsureDatabaseAsync(CancellationToken token = default)
        {
            if (isInitialized)
            {
                return;
            }

            await initializationLock.WaitAsync(token);

            try
            {
                if (isInitialized)
                {
                    return;
                }

                SqlConnectionStringBuilder builder = new(connectionString);
                string databaseName = builder.InitialCatalog;

                if (string.IsNullOrWhiteSpace(databaseName))
                {
                    throw new WorldStorageException(
                        "Ühendusstringis puudub andmebaasi nimi (Database=...).");
                }

                builder.InitialCatalog = "master";

                await using (SqlConnection master = new(builder.ConnectionString))
                {
                    await master.OpenAsync(token);

                    await using SqlCommand createDatabase = new(
                        "IF DB_ID(@name) IS NULL " +
                        "BEGIN " +
                        "  DECLARE @sql NVARCHAR(400) = " +
                        "    N'CREATE DATABASE ' + QUOTENAME(@name); " +
                        "  EXEC (@sql); " +
                        "END",
                        master);

                    createDatabase.Parameters.Add("@name", SqlDbType.NVarChar, 128)
                        .Value = databaseName;

                    await createDatabase.ExecuteNonQueryAsync(token);
                }

                await using (SqlConnection connection = new(connectionString))
                {
                    await connection.OpenAsync(token);

                    await using SqlCommand createTables =
                        new(CreateTablesSql, connection);

                    await createTables.ExecuteNonQueryAsync(token);
                }

                isInitialized = true;
            }
            finally
            {
                initializationLock.Release();
            }
        }

        private static async Task ExecuteAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            CancellationToken token)
        {
            await using SqlCommand command = new(sql, connection, transaction);
            await command.ExecuteNonQueryAsync(token);
        }

        private static async Task InsertWorldInfoAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            WorldDto world,
            CancellationToken token)
        {
            await using SqlCommand command = new(
                "INSERT INTO dbo.WorldInfo (Id, Version, SavedAtUtc) " +
                "VALUES (1, @version, @savedAtUtc);",
                connection,
                transaction);

            command.Parameters.Add("@version", SqlDbType.Int).Value =
                world.Version;
            command.Parameters.Add("@savedAtUtc", SqlDbType.DateTime2).Value =
                world.SavedAtUtc;

            await command.ExecuteNonQueryAsync(token);
        }

        private static async Task InsertGroupAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            GroupDto group,
            CancellationToken token)
        {
            await using SqlCommand command = new(
                "INSERT INTO dbo.RobotGroups (Id, Name) VALUES (@id, @name);",
                connection,
                transaction);

            command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value =
                group.Id;
            command.Parameters.Add("@name", SqlDbType.NVarChar, 200).Value =
                group.Name;

            await command.ExecuteNonQueryAsync(token);
        }

        private static async Task InsertRobotAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            RobotDto robot,
            CancellationToken token)
        {
            await using SqlCommand command = new(
                "INSERT INTO dbo.Robots (Id, RobotType, Name, Energy, GroupId) " +
                "VALUES (@id, @type, @name, @energy, @groupId);",
                connection,
                transaction);

            command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value =
                robot.Id;
            command.Parameters.Add("@type", SqlDbType.NVarChar, 50).Value =
                robot.Type;
            command.Parameters.Add("@name", SqlDbType.NVarChar, 200).Value =
                robot.Name;
            command.Parameters.Add("@energy", SqlDbType.Int).Value =
                robot.Energy;
            command.Parameters.Add("@groupId", SqlDbType.UniqueIdentifier).Value =
                robot.GroupId;

            await command.ExecuteNonQueryAsync(token);
        }

        private static async Task<WorldDto> ReadWorldInfoAsync(
            SqlConnection connection,
            CancellationToken token)
        {
            await using SqlCommand command = new(
                "SELECT Version, SavedAtUtc FROM dbo.WorldInfo WHERE Id = 1;",
                connection);

            await using SqlDataReader reader =
                await command.ExecuteReaderAsync(token);

            if (!await reader.ReadAsync(token))
            {
                throw new WorldDataException(
                    "Andmebaasis pole veel salvestatud maailma.");
            }

            return new WorldDto
            {
                Version = reader.GetInt32(0),
                SavedAtUtc = reader.GetDateTime(1)
            };
        }

        private static async Task<List<GroupDto>> ReadGroupsAsync(
            SqlConnection connection,
            CancellationToken token)
        {
            await using SqlCommand command = new(
                "SELECT Id, Name FROM dbo.RobotGroups ORDER BY Name;",
                connection);

            await using SqlDataReader reader =
                await command.ExecuteReaderAsync(token);

            List<GroupDto> groups = new();

            while (await reader.ReadAsync(token))
            {
                groups.Add(new GroupDto
                {
                    Id = reader.GetGuid(0),
                    Name = reader.GetString(1)
                });
            }

            return groups;
        }

        private static async Task<List<RobotDto>> ReadRobotsAsync(
            SqlConnection connection,
            CancellationToken token)
        {
            await using SqlCommand command = new(
                "SELECT Id, RobotType, Name, Energy, GroupId " +
                "FROM dbo.Robots ORDER BY Name;",
                connection);

            await using SqlDataReader reader =
                await command.ExecuteReaderAsync(token);

            List<RobotDto> robots = new();

            while (await reader.ReadAsync(token))
            {
                robots.Add(new RobotDto
                {
                    Id = reader.GetGuid(0),
                    Type = reader.GetString(1),
                    Name = reader.GetString(2),
                    Energy = reader.GetInt32(3),
                    GroupId = reader.GetGuid(4)
                });
            }

            return robots;
        }
    }
}
