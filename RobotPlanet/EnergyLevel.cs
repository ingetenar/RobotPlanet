using System;

namespace RobotPlanet.Core
{
    /// <summary>
    /// Vol.5 (DDD): väärtusobjekt (Value Object).
    /// Energiatasemel pole oma ID-d: kaks taset on võrdsed, kui nende väärtus
    /// on sama. Objekt on muutumatu – kulutamine ja laadimine loovad uue
    /// väärtuse. Reegel 0..100 on kirjas ühes kohas, mitte iga roboti sees.
    /// </summary>
    public readonly record struct EnergyLevel
    {
        public const int Min = 0;
        public const int Max = 100;

        public EnergyLevel(int value)
        {
            if (value < Min || value > Max)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    $"Energia peab olema vahemikus {Min} kuni {Max}.");
            }

            Value = value;
        }

        public int Value { get; }

        public bool CanSpend(int amount)
        {
            return amount > 0 && Value >= amount;
        }

        public bool CanCharge(int amount)
        {
            return amount > 0 && Value + amount <= Max;
        }

        public EnergyLevel Spend(int amount)
        {
            if (!CanSpend(amount))
            {
                throw new InvalidOperationException(
                    "Energiat pole piisavalt.");
            }

            return new EnergyLevel(Value - amount);
        }

        public EnergyLevel Charge(int amount)
        {
            if (!CanCharge(amount))
            {
                throw new InvalidOperationException(
                    $"Energiat ei saa laadida üle {Max}.");
            }

            return new EnergyLevel(Value + amount);
        }

        /// <summary>Lisab energiat, kuid mitte üle maksimumi.</summary>
        public EnergyLevel AddCapped(int amount)
        {
            if (amount <= 0)
            {
                return this;
            }

            return new EnergyLevel(Math.Min(Max, Value + amount));
        }

        public override string ToString()
        {
            return $"{Value}/{Max}";
        }
    }
}
