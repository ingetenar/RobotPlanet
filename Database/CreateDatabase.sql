-- Robot Planet Vol.4 – LocalDB andmebaasi ja tabelite loomine.
-- Käivita Visual Studio SQL Server Object Exploreris või käsuga:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -i Database\CreateDatabase.sql
-- Rakendus loob sama andmebaasi ja tabelid ka ise esimesel salvestamisel/laadimisel.

IF DB_ID(N'RobotPlanetDb') IS NULL
    CREATE DATABASE RobotPlanetDb;
GO

USE RobotPlanetDb;
GO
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
    );
GO
