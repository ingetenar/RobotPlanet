using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RobotPlanet.Core
{
    public abstract class Robot : INotifyPropertyChanged
    {
        // Vol.5: energia hoitakse väärtusobjektina (EnergyLevel).
        private EnergyLevel energy;
        private RobotGroup group;

        public Guid Id { get; }

        public string Name { get; }

        public RobotGroup Group
        {
            get => group;
            private set
            {
                if (ReferenceEquals(group, value))
                {
                    return;
                }

                group = value;
                OnPropertyChanged();
            }
        }

        public int Energy => energy.Value;

        public EnergyLevel EnergyLevel
        {
            get => energy;
            private set
            {
                if (energy == value)
                {
                    return;
                }

                energy = value;
                OnPropertyChanged(nameof(Energy));
                OnPropertyChanged();
            }
        }

        public List<string> Log { get; } = new();

        protected Robot(string name, int energy)
            : this(Guid.NewGuid(), name, energy, RobotGroup.CreateUnassigned())
        {
        }

        protected Robot(
            Guid id,
            string name,
            int energy,
            RobotGroup group)
        {
            if (id == Guid.Empty)
            {
                throw new ArgumentException(
                    "Roboti ID ei tohi olla tühi.");
            }

            ArgumentNullException.ThrowIfNull(group);

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Roboti nimi ei tohi olla tühi.");
            }

            // EnergyLevel kontrollib vahemikku 0..100 ise.
            EnergyLevel energyLevel = new(energy);

            Id = id;
            Name = name.Trim();
            this.energy = energyLevel;
            this.group = group;
        }

        /// <summary>
        /// Vol.5: internal – väljastpoolt Core-projekti saab rühma vahetada
        /// ainult agregaadi juure RobotWorld.MoveRobotToGroup kaudu,
        /// et rühma mahutavuse reeglist ei saaks mööda minna.
        /// </summary>
        internal string ChangeGroup(RobotGroup newGroup)
        {
            ArgumentNullException.ThrowIfNull(newGroup);

            if (newGroup.Id == Group.Id)
            {
                return $"{Name} on juba rühmas {Group.Name}.";
            }

            string oldGroupName = Group.Name;
            Group = newGroup;

            return
                $"{Name} viidi rühmast {oldGroupName} " +
                $"rühma {newGroup.Name}.";
        }

        public string Charge(int amount)
        {
            if (amount <= 0)
            {
                return "Laadimise kogus peab olema suurem kui null.";
            }

            if (!EnergyLevel.CanCharge(amount))
            {
                return $"{Name}: energiat ei saa laadida üle 100.";
            }

            EnergyLevel = EnergyLevel.Charge(amount);

            return
                $"{Name} laadis {amount} energiapunkti. " +
                $"Energia: {Energy}/100.";
        }

        protected bool TryUseEnergy(int amount)
        {
            if (!EnergyLevel.CanSpend(amount))
            {
                return false;
            }

            EnergyLevel = EnergyLevel.Spend(amount);
            return true;
        }

        protected void IncreaseEnergy(int amount)
        {
            EnergyLevel = EnergyLevel.AddCapped(amount);
        }

        public virtual void Welcome(Robot robot)
        {
            Log.Add(
                $"{Name} tervitab uut robotit {robot.Name}.");
        }

        public virtual void Goodbye(Robot robot)
        {
            Log.Add(
                $"{Name} jätab robotiga {robot.Name} hüvasti.");
        }

        public virtual void ReactToCrazyAction(Robot robot)
        {
            IncreaseEnergy(5);

            Log.Add(
                $"{Name} reageeris roboti {robot.Name} " +
                $"Crazy Action tegevusele. Energia: {Energy}/100.");
        }

        public abstract string PerformAction();

        public abstract string CrazyAction();

        public override string ToString()
        {
            return
                $"{Name} ({GetType().Name}, {Group.Name}) – " +
                $"energia: {Energy}/100";
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}