using RobotPlanet.Core;
using RobotPlanet.Core.Services;
using RobotPlanet.Core.Storage;
using RobotPlanet.WPF.Commands;
using RobotPlanet.WPF.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace RobotPlanet.WPF.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        // Vol.4: kõik Repository<T> hoidlad ja rühmad on ühes RobotWorld
        // objektis, et laadimisel saaks maailma korraga välja vahetada.
        private RobotWorld world = RobotWorld.CreateDefault();

        private readonly IFileDialogService fileDialogService;

        // Vol.5 (SRP/DIP): salvestamise sammud on rakendusteenuses.
        private readonly WorldPersistenceService persistenceService;

        private readonly Dictionary<Robot, int> readLogCounts = new();

        private RobotGroup? selectedNewRobotGroup;
        private RobotGroup? selectedTargetGroup;
        private string newGroupName = string.Empty;

        private WorldStorageOption? selectedStorageOption;
        private bool isBusy;
        private string storageStatus = "Maailma pole veel salvestatud.";

        private Robot? selectedRobot;
        private string selectedRepositoryName = "CleanerBot";
        private string newRobotName = string.Empty;
        private string newRobotEnergy = "100";
        private string searchText = string.Empty;

        private CancellationTokenSource? simulationCancellationTokenSource;
        private string simulationWorkload = "1000000";
        private string simulationStatus = "Valmis.";
        private string totalSimulationTime = "Total: 0 ms";
        private bool isSimulationRunning;
        private bool simulateError;

        public MainViewModel(
            IWorldStorage defaultStorage,
            IEnumerable<WorldStorageOption> storageOptions,
            IFileDialogService fileDialogService,
            WorldPersistenceService persistenceService)
        {
            ArgumentNullException.ThrowIfNull(defaultStorage);
            ArgumentNullException.ThrowIfNull(storageOptions);

            this.fileDialogService = fileDialogService
                ?? throw new ArgumentNullException(nameof(fileDialogService));

            this.persistenceService = persistenceService
                ?? throw new ArgumentNullException(nameof(persistenceService));

            foreach (WorldStorageOption option in storageOptions)
            {
                StorageOptions.Add(option);
            }

            // DI kaudu käivitamisel valitud teostus on vaikimisi valik.
            selectedStorageOption = StorageOptions.FirstOrDefault(
                option => ReferenceEquals(option.Storage, defaultStorage))
                ?? StorageOptions.FirstOrDefault();

            DefaultStorageText =
                $"DI kaudu valitud vaikimisi teostus: " +
                $"{defaultStorage.GetType().Name}";

            AddCommand = new RelayCommand(
                AddRobot,
                CanAddRobot);

            RemoveCommand = new RelayCommand(
                RemoveRobot,
                () => SelectedRobot != null);

            PerformActionCommand = new RelayCommand(
                PerformAction,
                () => SelectedRobot != null);

            CrazyActionCommand = new RelayCommand(
                CrazyAction,
                () => SelectedRobot != null);

            ChargeCommand = new RelayCommand(
                Charge,
                () => SelectedRobot is IChargeable);

            ScanCommand = new RelayCommand(
                Scan,
                () => SelectedRobot is IScan);

            RepairCommand = new RelayCommand(
                Repair,
                () => SelectedRobot is IRepair);

            ApplyLinqCommand = new RelayCommand(
                RefreshDisplayedRobots);

            RunSequentialCommand = new RelayCommand(
                RunSequential,
                CanRunSimulation);

            RunParallelCommand = new RelayCommand(
                RunParallel,
                CanRunSimulation);

            CancelSimulationCommand = new RelayCommand(
                CancelSimulation,
                () => IsSimulationRunning);

            AddGroupCommand = new RelayCommand(
                AddGroup,
                () => !string.IsNullOrWhiteSpace(NewGroupName));

            ChangeGroupCommand = new RelayCommand(
                ChangeGroup,
                () => SelectedRobot != null && SelectedTargetGroup != null);

            SaveWorldCommand = new RelayCommand(
                SaveWorld,
                () => !IsBusy && SelectedStorageOption != null);

            LoadWorldCommand = new RelayCommand(
                LoadWorld,
                () => !IsBusy && SelectedStorageOption != null);

            LogMessage("Rakendus käivitati.");
            LogMessage(DefaultStorageText);
            RefreshGroups();
            RefreshDisplayedRobots();
            RefreshSimulationOptions();
        }

        public ObservableCollection<string> RepositoryNames { get; } =
            new(RobotFactory.KnownTypes);

        public ObservableCollection<RobotGroup> Groups { get; } = new();

        public ObservableCollection<WorldStorageOption> StorageOptions { get; } = new();

        public string DefaultStorageText { get; }

        public ObservableCollection<Robot> Robots { get; } = new();

        public ObservableCollection<string> SummaryResults { get; } = new();

        public ObservableCollection<string> LogMessages { get; } = new();

        public ObservableCollection<SimulationRobotOption>
            SimulationRobotOptions
        { get; } = new();

        public ObservableCollection<string>
            SimulationResults
        { get; } = new();

        public string SelectedRepositoryName
        {
            get => selectedRepositoryName;

            set
            {
                if (selectedRepositoryName == value)
                {
                    return;
                }

                selectedRepositoryName = value;
                OnPropertyChanged();

                SelectedRobot = null;
                RefreshDisplayedRobots();
            }
        }

        public string NewRobotName
        {
            get => newRobotName;

            set
            {
                if (newRobotName == value)
                {
                    return;
                }

                newRobotName = value;
                OnPropertyChanged();

                RaiseAddCanExecuteChanged();
            }
        }

        public string NewRobotEnergy
        {
            get => newRobotEnergy;

            set
            {
                if (newRobotEnergy == value)
                {
                    return;
                }

                newRobotEnergy = value;
                OnPropertyChanged();

                RaiseAddCanExecuteChanged();
            }
        }

        public string SearchText
        {
            get => searchText;

            set
            {
                if (searchText == value)
                {
                    return;
                }

                searchText = value;
                OnPropertyChanged();

                RefreshDisplayedRobots();
            }
        }

        public Robot? SelectedRobot
        {
            get => selectedRobot;

            set
            {
                if (ReferenceEquals(selectedRobot, value))
                {
                    return;
                }

                selectedRobot = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedRobotDetails));
                OnPropertyChanged(nameof(SelectedRobotEnergyText));

                SelectedTargetGroup = value?.Group;

                RaiseRobotCommandCanExecuteChanged();
            }
        }

        public string SelectedRobotDetails
        {
            get
            {
                if (SelectedRobot == null)
                {
                    return "Robot pole valitud.";
                }

                return
                    $"Nimi: {SelectedRobot.Name}\n" +
                    $"Tüüp: {SelectedRobot.GetType().Name}\n" +
                    $"Rühm: {SelectedRobot.Group.Name}\n" +
                    $"ID: {SelectedRobot.Id}\n" +
                    $"Võimed: {GetRobotAbilities(SelectedRobot)}";
            }
        }

        public string SelectedRobotEnergyText
        {
            get
            {
                if (SelectedRobot == null)
                {
                    return "0/100";
                }

                return $"{SelectedRobot.Energy}/100";
            }
        }

        public string SimulationWorkload
        {
            get => simulationWorkload;

            set
            {
                if (simulationWorkload == value)
                {
                    return;
                }

                simulationWorkload = value;
                OnPropertyChanged();
                RaiseSimulationCanExecuteChanged();
            }
        }

        public string SimulationStatus
        {
            get => simulationStatus;

            private set
            {
                if (simulationStatus == value)
                {
                    return;
                }

                simulationStatus = value;
                OnPropertyChanged();
            }
        }

        public string TotalSimulationTime
        {
            get => totalSimulationTime;

            private set
            {
                if (totalSimulationTime == value)
                {
                    return;
                }

                totalSimulationTime = value;
                OnPropertyChanged();
            }
        }

        public bool IsSimulationRunning
        {
            get => isSimulationRunning;

            private set
            {
                if (isSimulationRunning == value)
                {
                    return;
                }

                isSimulationRunning = value;
                OnPropertyChanged();
                RaiseSimulationCanExecuteChanged();
            }
        }

        public bool SimulateError
        {
            get => simulateError;

            set
            {
                if (simulateError == value)
                {
                    return;
                }

                simulateError = value;
                OnPropertyChanged();
            }
        }

        public ICommand AddCommand { get; }

        public ICommand RemoveCommand { get; }

        public ICommand PerformActionCommand { get; }

        public ICommand CrazyActionCommand { get; }

        public ICommand ChargeCommand { get; }

        public ICommand ScanCommand { get; }

        public ICommand RepairCommand { get; }

        public ICommand ApplyLinqCommand { get; }

        public ICommand RunSequentialCommand { get; }

        public ICommand RunParallelCommand { get; }

        public ICommand CancelSimulationCommand { get; }

        public ICommand AddGroupCommand { get; }

        public ICommand ChangeGroupCommand { get; }

        public ICommand SaveWorldCommand { get; }

        public ICommand LoadWorldCommand { get; }

        public RobotGroup? SelectedNewRobotGroup
        {
            get => selectedNewRobotGroup;

            set
            {
                if (ReferenceEquals(selectedNewRobotGroup, value))
                {
                    return;
                }

                selectedNewRobotGroup = value;
                OnPropertyChanged();
                RaiseAddCanExecuteChanged();
            }
        }

        public RobotGroup? SelectedTargetGroup
        {
            get => selectedTargetGroup;

            set
            {
                if (ReferenceEquals(selectedTargetGroup, value))
                {
                    return;
                }

                selectedTargetGroup = value;
                OnPropertyChanged();
                RaiseCanExecuteChanged(ChangeGroupCommand);
            }
        }

        public string NewGroupName
        {
            get => newGroupName;

            set
            {
                if (newGroupName == value)
                {
                    return;
                }

                newGroupName = value;
                OnPropertyChanged();
                RaiseCanExecuteChanged(AddGroupCommand);
            }
        }

        public WorldStorageOption? SelectedStorageOption
        {
            get => selectedStorageOption;

            set
            {
                if (ReferenceEquals(selectedStorageOption, value))
                {
                    return;
                }

                selectedStorageOption = value;
                OnPropertyChanged();
                RaiseStorageCanExecuteChanged();
            }
        }

        public bool IsBusy
        {
            get => isBusy;

            private set
            {
                if (isBusy == value)
                {
                    return;
                }

                isBusy = value;
                OnPropertyChanged();
                RaiseStorageCanExecuteChanged();
            }
        }

        public string StorageStatus
        {
            get => storageStatus;

            private set
            {
                if (storageStatus == value)
                {
                    return;
                }

                storageStatus = value;
                OnPropertyChanged();
            }
        }

        private bool CanAddRobot()
        {
            if (string.IsNullOrWhiteSpace(NewRobotName))
            {
                return false;
            }

            if (!int.TryParse(NewRobotEnergy, out int energy))
            {
                return false;
            }

            return energy >= 0 &&
                   energy <= 100 &&
                   SelectedNewRobotGroup != null;
        }

        private void AddRobot()
        {
            if (!int.TryParse(NewRobotEnergy, out int energy))
            {
                LogMessage("Viga: energia peab olema täisarv.");
                return;
            }

            if (energy < 0 || energy > 100)
            {
                LogMessage(
                    "Viga: energia peab olema vahemikus 0 kuni 100.");
                return;
            }

            try
            {
                Robot robot = CreateAndAddRobot(energy);

                RefreshDisplayedRobots();
                RefreshSimulationOptions();
                SelectedRobot = robot;

                SyncRobotLogs();

                LogMessage(
                    $"Lisati {robot.GetType().Name} nimega " +
                    $"{robot.Name} rühma {robot.Group.Name}. " +
                    $"Energia: {robot.Energy}/100.");

                NewRobotName = string.Empty;
                NewRobotEnergy = "100";
            }
            catch (ArgumentException exception)
            {
                LogMessage($"Viga: {exception.Message}");
            }
            catch (InvalidOperationException exception)
            {
                // Vol.5: domeenireegel (nt rühm on täis).
                LogMessage($"Viga: {exception.Message}");
            }
            catch (Exception exception)
            {
                LogMessage(
                    $"Viga: {exception.GetType().Name}: " +
                    $"{exception.Message}");
            }
        }

        private Robot CreateAndAddRobot(int energy)
        {
            RobotGroup group = SelectedNewRobotGroup
                ?? throw new ArgumentException("Vali robotile rühm.");

            Robot robot = RobotFactory.Create(
                SelectedRepositoryName,
                Guid.NewGuid(),
                NewRobotName,
                energy,
                group);

            world.Add(robot);
            return robot;
        }

        private void RemoveRobot()
        {
            if (SelectedRobot == null)
            {
                return;
            }

            Robot removedRobot = SelectedRobot;

            try
            {
                world.Remove(removedRobot);
            }
            catch (InvalidOperationException exception)
            {
                LogMessage($"Viga: {exception.Message}");
                return;
            }

            SelectedRobot = null;

            RefreshDisplayedRobots();
            RefreshSimulationOptions();
            SyncRobotLogs();

            readLogCounts.Remove(removedRobot);

            LogMessage(
                $"Eemaldati {removedRobot.GetType().Name} nimega " +
                $"{removedRobot.Name}.");
        }

        private void PerformAction()
        {
            if (SelectedRobot == null)
            {
                return;
            }

            string result = SelectedRobot.PerformAction();

            LogMessage(result);
            RefreshRobotState();
        }

        private void CrazyAction()
        {
            if (SelectedRobot == null)
            {
                return;
            }

            string result;

            try
            {
                result = world.TriggerCrazyAction(SelectedRobot);
            }
            catch (InvalidOperationException exception)
            {
                LogMessage($"Viga: {exception.Message}");
                return;
            }

            LogMessage(result);

            SyncRobotLogs();
            RefreshRobotState();
        }

        private void Charge()
        {
            if (SelectedRobot is not IChargeable chargeable)
            {
                return;
            }

            string result = chargeable.Charge(10);

            LogMessage(result);
            RefreshRobotState();
        }

        private void Scan()
        {
            if (SelectedRobot is not IScan scanner)
            {
                return;
            }

            string result = scanner.Scan();

            LogMessage(result);
            RefreshRobotState();
        }

        private void Repair()
        {
            if (SelectedRobot is not IRepair repairable)
            {
                return;
            }

            string result = repairable.Repair();

            LogMessage(result);
            RefreshRobotState();
        }

        private void RefreshDisplayedRobots()
        {
            Robot? previousSelection = SelectedRobot;

            IEnumerable<Robot> filteredRobots =
                RobotQueries.SearchByName(
                    GetSelectedRepositoryRobots(),
                    SearchText);

            IEnumerable<Robot> sortedRobots =
                RobotQueries.SortByName(filteredRobots);

            Robots.Clear();

            foreach (Robot robot in sortedRobots)
            {
                Robots.Add(robot);
            }

            RefreshSummary();

            if (previousSelection != null &&
                Robots.Contains(previousSelection))
            {
                SelectedRobot = previousSelection;
            }
            else if (previousSelection != null)
            {
                SelectedRobot = null;
            }
        }

        private void RefreshSummary()
        {
            SummaryResults.Clear();

            IEnumerable<string> summary =
                RobotQueries.GroupByType(GetAllRobots());

            foreach (string line in summary)
            {
                SummaryResults.Add(line);
            }

            if (SummaryResults.Count == 0)
            {
                SummaryResults.Add("Roboteid pole lisatud.");
            }
        }

        private IEnumerable<Robot> GetSelectedRepositoryRobots()
        {
            return world.GetByType(SelectedRepositoryName);
        }

        private IEnumerable<Robot> GetAllRobots()
        {
            return world.GetAll();
        }

        private void SyncRobotLogs()
        {
            foreach (Robot robot in GetAllRobots())
            {
                int startIndex = readLogCounts.TryGetValue(
                    robot,
                    out int savedCount)
                    ? savedCount
                    : 0;

                for (int index = startIndex;
                     index < robot.Log.Count;
                     index++)
                {
                    LogMessage(robot.Log[index]);
                }

                readLogCounts[robot] = robot.Log.Count;
            }
        }

        private void RefreshRobotState()
        {
            OnPropertyChanged(nameof(SelectedRobot));
            OnPropertyChanged(nameof(SelectedRobotDetails));
            OnPropertyChanged(nameof(SelectedRobotEnergyText));

            RefreshDisplayedRobots();
        }

        private void LogMessage(string message)
        {
            LogMessages.Insert(
                0,
                $"{DateTime.Now:HH:mm:ss} – {message}");
        }

        private static string GetRobotAbilities(Robot robot)
        {
            List<string> abilities = new()
            {
                "tavaline tegevus",
                "Crazy Action"
            };

            if (robot is IChargeable)
            {
                abilities.Add("laadimine");
            }

            if (robot is IScan)
            {
                abilities.Add("skaneerimine");
            }

            if (robot is IRepair)
            {
                abilities.Add("parandamine");
            }

            return string.Join(", ", abilities);
        }

        private void RefreshSimulationOptions()
        {
            List<Robot> previouslySelected = SimulationRobotOptions
                .Where(option => option.IsSelected)
                .Select(option => option.Robot)
                .ToList();

            SimulationRobotOptions.Clear();

            foreach (Robot robot in GetAllRobots())
            {
                SimulationRobotOption option =
                    new SimulationRobotOption(robot);

                option.IsSelected =
                    previouslySelected.Contains(robot);

                option.PropertyChanged += (_, eventArgs) =>
                {
                    if (eventArgs.PropertyName ==
                        nameof(SimulationRobotOption.IsSelected))
                    {
                        RaiseSimulationCanExecuteChanged();
                    }
                };

                SimulationRobotOptions.Add(option);
            }

            RaiseSimulationCanExecuteChanged();
        }

        private bool CanRunSimulation()
        {
            if (IsSimulationRunning)
            {
                return false;
            }

            if (!int.TryParse(
                SimulationWorkload,
                out int workload))
            {
                return false;
            }

            if (workload <= 0)
            {
                return false;
            }

            return SimulationRobotOptions.Count(
                option => option.IsSelected) >= 3;
        }

        private async void RunSequential()
        {
            await RunSimulationAsync(false);
        }

        private async void RunParallel()
        {
            await RunSimulationAsync(true);
        }

        private async Task RunSimulationAsync(bool parallel)
        {
            if (!int.TryParse(
                SimulationWorkload,
                out int workload) ||
                workload <= 0)
            {
                SimulationStatus =
                    "Viga: workload peab olema positiivne täisarv.";

                return;
            }

            List<SimulationRobotOption> selectedOptions =
                SimulationRobotOptions
                    .Where(option => option.IsSelected)
                    .ToList();

            if (selectedOptions.Count < 3)
            {
                SimulationStatus =
                    "Vali vähemalt kolm robotit.";

                return;
            }

            simulationCancellationTokenSource?.Dispose();

            simulationCancellationTokenSource =
                new CancellationTokenSource();

            CancellationToken cancellationToken =
                simulationCancellationTokenSource.Token;

            IsSimulationRunning = true;
            SimulationResults.Clear();
            TotalSimulationTime = "Total: running...";

            SimulationStatus = parallel
                ? "Parallel simulation is running..."
                : "Sequential simulation is running...";

            Stopwatch totalStopwatch = Stopwatch.StartNew();

            try
            {
                List<SimulationResult> results;

                if (parallel)
                {
                    results =
                        await RunParallelSimulationsAsync(
                            selectedOptions,
                            workload,
                            cancellationToken);
                }
                else
                {
                    results =
                        await RunSequentialSimulationsAsync(
                            selectedOptions,
                            workload,
                            cancellationToken);
                }

                foreach (SimulationResult result in results)
                {
                    SimulationResults.Add(
                        FormatSimulationResult(result));
                }

                if (results.Any(result => result.IsCancelled))
                {
                    SimulationStatus =
                        "Simulation was cancelled.";
                }
                else if (results.Any(result => result.HasError))
                {
                    SimulationStatus =
                        "Simulation completed with errors.";
                }
                else
                {
                    SimulationStatus =
                        "Simulation completed successfully.";
                }
            }
            catch (Exception exception)
            {
                SimulationStatus =
                    $"Unexpected error: {exception.Message}";
            }
            finally
            {
                totalStopwatch.Stop();

                TotalSimulationTime =
                    $"Total: {totalStopwatch.ElapsedMilliseconds} ms";

                IsSimulationRunning = false;

                simulationCancellationTokenSource?.Dispose();
                simulationCancellationTokenSource = null;
            }
        }

        private async Task<List<SimulationResult>>
            RunSequentialSimulationsAsync(
                List<SimulationRobotOption> selectedOptions,
                int workload,
                CancellationToken cancellationToken)
        {
            List<SimulationResult> results = new();
            RobotCpuSimulator simulator = new();

            for (int index = 0;
                 index < selectedOptions.Count;
                 index++)
            {
                SimulationRobotOption option =
                    selectedOptions[index];

                bool forceError =
                    SimulateError && index == 0;

                SimulationResult result = await Task.Run(
                    () => simulator.RunSimulation(
                        option.Robot.Name,
                        option.Robot.Energy,
                        workload,
                        cancellationToken,
                        forceError));

                results.Add(result);
            }

            return results;
        }

        private async Task<List<SimulationResult>>
            RunParallelSimulationsAsync(
                List<SimulationRobotOption> selectedOptions,
                int workload,
                CancellationToken cancellationToken)
        {
            RobotCpuSimulator simulator = new();

            List<Task<SimulationResult>> tasks =
                new List<Task<SimulationResult>>();

            for (int index = 0;
                 index < selectedOptions.Count;
                 index++)
            {
                SimulationRobotOption option =
                    selectedOptions[index];

                bool forceError =
                    SimulateError && index == 0;

                Task<SimulationResult> task = Task.Run(
                    () => simulator.RunSimulation(
                        option.Robot.Name,
                        option.Robot.Energy,
                        workload,
                        cancellationToken,
                        forceError));

                tasks.Add(task);
            }

            SimulationResult[] results =
                await Task.WhenAll(tasks);

            return results.ToList();
        }

        private void CancelSimulation()
        {
            if (!IsSimulationRunning)
            {
                return;
            }

            SimulationStatus = "Cancellation requested...";
            simulationCancellationTokenSource?.Cancel();
        }

        private static string FormatSimulationResult(
            SimulationResult result)
        {
            string status;

            if (result.IsSuccessful)
            {
                status = "Completed";
            }
            else if (result.IsCancelled)
            {
                status = "Cancelled";
            }
            else
            {
                status = "Error";
            }

            return
                $"{result.RobotName} | " +
                $"{status} | " +
                $"{result.FinalState} | " +
                $"{result.ResultMessage} | " +
                $"{result.DurationMilliseconds} ms";
        }

        // ===================== Vol.4: rühmad =====================

        private void AddGroup()
        {
            try
            {
                RobotGroup group = world.AddGroup(NewGroupName);

                RefreshGroups();
                SelectedNewRobotGroup = group;
                NewGroupName = string.Empty;

                LogMessage($"Lisati rühm {group.Name}.");
            }
            catch (ArgumentException exception)
            {
                LogMessage($"Viga: {exception.Message}");
            }
        }

        private void ChangeGroup()
        {
            if (SelectedRobot == null || SelectedTargetGroup == null)
            {
                return;
            }

            try
            {
                // Vol.5: rühma vahetus käib agregaadi juure kaudu,
                // mis kontrollib rühma mahutavust.
                string result = world.MoveRobotToGroup(
                    SelectedRobot,
                    SelectedTargetGroup);

                LogMessage(result);
            }
            catch (InvalidOperationException exception)
            {
                LogMessage($"Viga: {exception.Message}");
            }

            RefreshRobotState();
        }

        private void RefreshGroups()
        {
            Guid? previousNewGroupId = SelectedNewRobotGroup?.Id;

            Groups.Clear();

            foreach (RobotGroup group in world.Groups.OrderBy(g => g.Name))
            {
                Groups.Add(group);
            }

            SelectedNewRobotGroup =
                Groups.FirstOrDefault(group => group.Id == previousNewGroupId)
                ?? Groups.FirstOrDefault();

            SelectedTargetGroup = SelectedRobot?.Group;
        }

        // ============ Vol.4: maailma salvestamine ja laadimine ============

        private async void SaveWorld()
        {
            await SaveWorldAsync();
        }

        private async void LoadWorld()
        {
            await LoadWorldAsync();
        }

        private async Task SaveWorldAsync()
        {
            WorldStorageOption? option = SelectedStorageOption;

            if (option == null || IsBusy)
            {
                return;
            }

            string path = option.Name;

            if (option.RequiresFile)
            {
                string? selectedPath = fileDialogService.ShowSaveFileDialog(
                    option.FileFilter!,
                    option.FileExtension!,
                    $"robotplanet-world{option.FileExtension}");

                if (selectedPath == null)
                {
                    return;
                }

                path = selectedPath;
            }

            IsBusy = true;
            StorageStatus = $"Salvestan ({option.Name})...";

            try
            {
                using CancellationTokenSource timeout =
                    new(TimeSpan.FromSeconds(60));

                WorldSaveResult saved = await persistenceService.SaveAsync(
                    world,
                    option.Storage,
                    path,
                    timeout.Token);

                string target = option.RequiresFile ? path : "LocalDB andmebaas";

                StorageStatus =
                    $"Salvestatud {DateTime.Now:HH:mm:ss}: " +
                    $"{saved.RobotCount} robotit, {saved.GroupCount} rühma → " +
                    $"{target}";

                LogMessage(
                    $"Maailm salvestati ({option.Storage.GetType().Name}): " +
                    $"{target}.");
            }
            catch (Exception exception) when (IsExpectedStorageError(exception))
            {
                ReportStorageError("Salvestamine ebaõnnestus", exception);
            }
            catch (Exception exception)
            {
                ReportStorageError(
                    "Salvestamine ebaõnnestus",
                    new WorldStorageException(
                        $"Ootamatu viga: {exception.Message}",
                        exception));
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadWorldAsync()
        {
            WorldStorageOption? option = SelectedStorageOption;

            if (option == null || IsBusy)
            {
                return;
            }

            string path = option.Name;

            if (option.RequiresFile)
            {
                string? selectedPath =
                    fileDialogService.ShowOpenFileDialog(option.FileFilter!);

                if (selectedPath == null)
                {
                    return;
                }

                path = selectedPath;
            }

            IsBusy = true;
            StorageStatus = $"Laadin ({option.Name})...";

            try
            {
                using CancellationTokenSource timeout =
                    new(TimeSpan.FromSeconds(60));

                // Uus maailm luuakse ja kontrollitakse täielikult enne,
                // kui senine maailm välja vahetatakse.
                RobotWorld loadedWorld = await persistenceService.LoadAsync(
                    option.Storage,
                    path,
                    timeout.Token);

                ReplaceWorld(loadedWorld);

                int robotCount = loadedWorld.GetAll().Count();
                int groupCount = loadedWorld.Groups.Count;

                string source = option.RequiresFile ? path : "LocalDB andmebaas";

                StorageStatus =
                    $"Laaditud {DateTime.Now:HH:mm:ss}: " +
                    $"{robotCount} robotit, {groupCount} rühma ← " +
                    $"{source}";

                LogMessage(
                    $"Maailm laaditi ({option.Storage.GetType().Name}): " +
                    $"{robotCount} robotit, {groupCount} rühma.");
            }
            catch (Exception exception) when (IsExpectedStorageError(exception))
            {
                ReportStorageError("Laadimine ebaõnnestus", exception);
            }
            catch (Exception exception)
            {
                ReportStorageError(
                    "Laadimine ebaõnnestus",
                    new WorldStorageException(
                        $"Ootamatu viga: {exception.Message}",
                        exception));
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ReplaceWorld(RobotWorld loadedWorld)
        {
            SelectedRobot = null;

            world = loadedWorld;
            readLogCounts.Clear();

            // Taastamise ajal lisatud logikirjeid ei näidata uuesti.
            foreach (Robot robot in world.GetAll())
            {
                readLogCounts[robot] = robot.Log.Count;
            }

            RefreshGroups();
            RefreshDisplayedRobots();
            RefreshSimulationOptions();
        }

        private static bool IsExpectedStorageError(Exception exception)
        {
            return exception is WorldStorageException
                or IOException
                or UnauthorizedAccessException
                or ArgumentException
                or OperationCanceledException;
        }

        private void ReportStorageError(string title, Exception exception)
        {
            string message = exception switch
            {
                OperationCanceledException =>
                    "Toiming katkestati, sest see võttis liiga kaua aega.",
                UnauthorizedAccessException =>
                    "Faili kasutamiseks puuduvad õigused.",
                IOException =>
                    $"Failiga töötamisel tekkis viga: {exception.Message}",
                _ => exception.Message
            };

            StorageStatus = $"{title}. Senine maailm jäi alles.";

            LogMessage($"Viga: {title.ToLowerInvariant()}: {message}");

            fileDialogService.ShowError(
                title,
                message + "\n\nSenine maailm jäi muutmata.");
        }

        private void RaiseStorageCanExecuteChanged()
        {
            RaiseCanExecuteChanged(SaveWorldCommand);
            RaiseCanExecuteChanged(LoadWorldCommand);
        }

        private void RaiseAddCanExecuteChanged()
        {
            RaiseCanExecuteChanged(AddCommand);
        }

        private void RaiseRobotCommandCanExecuteChanged()
        {
            RaiseCanExecuteChanged(RemoveCommand);
            RaiseCanExecuteChanged(PerformActionCommand);
            RaiseCanExecuteChanged(CrazyActionCommand);
            RaiseCanExecuteChanged(ChargeCommand);
            RaiseCanExecuteChanged(ScanCommand);
            RaiseCanExecuteChanged(RepairCommand);
            RaiseCanExecuteChanged(ChangeGroupCommand);
        }

        private void RaiseSimulationCanExecuteChanged()
        {
            RaiseCanExecuteChanged(RunSequentialCommand);
            RaiseCanExecuteChanged(RunParallelCommand);
            RaiseCanExecuteChanged(CancelSimulationCommand);
        }

        private static void RaiseCanExecuteChanged(ICommand command)
        {
            if (command is RelayCommand relayCommand)
            {
                relayCommand.RaiseCanExecuteChanged();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}