// StationCatchUp.cs - Works through the seconds a smelter was not running, without writing every one (SIM-17).

namespace KyPerformanceAndNetworking.Features.Stations.Domain;

/// <summary>
///     Works through the seconds a smelter was not running, without writing every one to its record (SIM-17). The sums
///     are the game's own, second by second and with its rounding, so fuel and progress come out the same to the last
///     digit.
/// </summary>
internal sealed class StationCatchUp
{
    private const float NoFuel = 0.0001f;

    /// <param name="maxFuel">The fuel a station can hold; 0 for one that needs none.</param>
    /// <param name="fuelPerProduct">Fuel for one product.</param>
    /// <param name="secondsPerProduct">Seconds for one product; the caller makes sure that it is more than 0.</param>
    /// <param name="progressPerSecond">1, or the power of the wind for a windmill.</param>
    internal StationCatchUp(int maxFuel, int fuelPerProduct, float secondsPerProduct, float progressPerSecond)
    {
        _maxFuel = maxFuel;
        _fuelPerProduct = fuelPerProduct;
        _secondsPerProduct = secondsPerProduct;
        _progressPerSecond = progressPerSecond;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"StationCatchUp: {secondsPerProduct:0.0}s per product, power={progressPerSecond:0.00}");
        }
    }

    private readonly int _fuelPerProduct;
    private readonly int _maxFuel;
    private readonly float _progressPerSecond;
    private readonly float _secondsPerProduct;

    internal float Fuel { get; set; }

    /// <summary>Seconds of work on the current product.</summary>
    internal float Progress { get; set; }

    /// <summary>Did the last <see cref="Run" /> end because a product is ready?</summary>
    internal bool Finished { get; private set; }

    /// <summary>
    ///     Works until a product is ready or the seconds are used up. Expected outcome: the seconds used; all of them
    ///     when the fuel ran out, because nothing can happen after that.
    /// </summary>
    internal int Run(int seconds)
    {
        Finished = false;
        int used = 0;
        while (used < seconds && !Finished && (_maxFuel == 0 || Fuel > 0f))
        {
            Second();
            used++;
        }

        int counted = Finished ? used : seconds;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"StationCatchUp.Run: worked {used} of {seconds}s, fuel={Fuel:0.00}, ready={Finished}");
        }

        return counted;
    }

    // the casts keep the rounding of a value that was stored and read again, as in the game
    private void Second()
    {
        if (_maxFuel > 0)
        {
            float secondsPerFuel = (float)(_secondsPerProduct / (float)_fuelPerProduct);
            Fuel = (float)(Fuel - _progressPerSecond / secondsPerFuel);
            Fuel = Fuel < NoFuel ? 0f : Fuel;
        }

        Progress = (float)(Progress + _progressPerSecond);
        Finished = Progress >= _secondsPerProduct;
        Progress = Finished ? 0f : Progress;
        if (RuleLog.Due("StationCatchUp.Second", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StationCatchUp.Second", RuleLog.DetailSeconds,
                $"StationCatchUp.Second: fuel={Fuel:0.000}, progress={Progress:0.0}s");
        }
    }
}
