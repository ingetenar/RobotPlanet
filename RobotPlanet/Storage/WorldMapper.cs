using System;
using System.Collections.Generic;
using System.Linq;

namespace RobotPlanet.Core.Storage
{
    /// <summary>
    /// Teisendab domeenimudeli (RobotWorld) DTO-deks ja tagasi.
    /// Laadimisel kontrollitakse kõik andmed enne, kui uus maailm luuakse.
    /// </summary>
    public static class WorldMapper
    {
        public static WorldDto ToDto(RobotWorld world)
        {
            ArgumentNullException.ThrowIfNull(world);

            List<Robot> robots = world.GetAll().ToList();

            // Rühmad: maailma rühmad + robotite rühmad, mida loendis veel pole.
            List<RobotGroup> groups = world.Groups
                .Concat(robots.Select(robot => robot.Group))
                .GroupBy(group => group.Id)
                .Select(sameId => sameId.First())
                .ToList();

            return new WorldDto
            {
                Version = WorldDto.CurrentVersion,
                SavedAtUtc = DateTime.UtcNow,
                Groups = groups
                    .Select(group => new GroupDto
                    {
                        Id = group.Id,
                        Name = group.Name
                    })
                    .ToList(),
                Robots = robots
                    .Select(robot => new RobotDto
                    {
                        Id = robot.Id,
                        Type = robot.GetType().Name,
                        Name = robot.Name,
                        Energy = robot.Energy,
                        GroupId = robot.Group.Id
                    })
                    .ToList()
            };
        }

        /// <summary>
        /// Loob DTO põhjal täiesti uue maailma: õiged robotitüübid,
        /// nende Repository&lt;T&gt; hoidlad ja reaktsioonide seosed.
        /// Vigaste andmete korral visatakse WorldDataException.
        /// </summary>
        public static RobotWorld FromDto(WorldDto? dto)
        {
            Validate(dto);

            RobotWorld world = new();

            foreach (GroupDto groupDto in dto!.Groups)
            {
                world.AddGroup(new RobotGroup(groupDto.Id, groupDto.Name));
            }

            foreach (RobotDto robotDto in dto.Robots)
            {
                RobotGroup group = world.FindGroup(robotDto.GroupId)!;

                Robot robot;

                try
                {
                    robot = RobotFactory.Create(
                        robotDto.Type,
                        robotDto.Id,
                        robotDto.Name,
                        robotDto.Energy,
                        group);
                }
                catch (ArgumentException exception)
                {
                    throw new WorldDataException(
                        $"Robotit „{robotDto.Name}” ei saa taastada: " +
                        exception.Message,
                        exception);
                }

                try
                {
                    world.Restore(robot);
                }
                catch (InvalidOperationException exception)
                {
                    // Vol.5: ka taastamisel kehtivad agregaadi reeglid
                    // (nt rühma mahutavus).
                    throw new WorldDataException(
                        $"Robotit „{robotDto.Name}” ei saa taastada: " +
                        exception.Message,
                        exception);
                }
            }

            return world;
        }

        private static void Validate(WorldDto? dto)
        {
            if (dto == null)
            {
                throw new WorldDataException("Fail ei sisalda maailma andmeid.");
            }

            if (dto.Version != WorldDto.CurrentVersion)
            {
                throw new WorldDataException(
                    $"Toetamata andmevorming (versioon {dto.Version}). " +
                    $"Oodati versiooni {WorldDto.CurrentVersion}.");
            }

            if (dto.Groups == null || dto.Robots == null)
            {
                throw new WorldDataException(
                    "Maailma andmetes puudub rühmade või robotite loend.");
            }

            HashSet<Guid> groupIds = new();
            HashSet<string> groupNames = new(StringComparer.OrdinalIgnoreCase);

            foreach (GroupDto? group in dto.Groups)
            {
                if (group == null || group.Id == Guid.Empty)
                {
                    throw new WorldDataException("Rühmal puudub ID.");
                }

                if (string.IsNullOrWhiteSpace(group.Name))
                {
                    throw new WorldDataException(
                        $"Rühmal {group.Id} puudub nimi.");
                }

                if (!groupIds.Add(group.Id))
                {
                    throw new WorldDataException(
                        $"Rühma ID {group.Id} esineb mitu korda.");
                }

                if (!groupNames.Add(group.Name.Trim()))
                {
                    throw new WorldDataException(
                        $"Rühma nimi „{group.Name}” esineb mitu korda.");
                }
            }

            HashSet<Guid> robotIds = new();

            foreach (RobotDto? robot in dto.Robots)
            {
                if (robot == null || robot.Id == Guid.Empty)
                {
                    throw new WorldDataException("Robotil puudub ID.");
                }

                if (!robotIds.Add(robot.Id))
                {
                    throw new WorldDataException(
                        $"Roboti ID {robot.Id} esineb mitu korda.");
                }

                if (!RobotFactory.IsKnownType(robot.Type))
                {
                    throw new WorldDataException(
                        $"Tundmatu roboti tüüp „{robot.Type}”.");
                }

                if (string.IsNullOrWhiteSpace(robot.Name))
                {
                    throw new WorldDataException(
                        $"Robotil {robot.Id} puudub nimi.");
                }

                if (robot.Energy < 0 || robot.Energy > 100)
                {
                    throw new WorldDataException(
                        $"Roboti „{robot.Name}” energia {robot.Energy} " +
                        "ei ole vahemikus 0 kuni 100.");
                }

                if (!groupIds.Contains(robot.GroupId))
                {
                    throw new WorldDataException(
                        $"Robot „{robot.Name}” viitab olematule rühmale " +
                        $"{robot.GroupId}.");
                }
            }
        }
    }
}
