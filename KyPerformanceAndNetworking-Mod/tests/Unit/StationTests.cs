// StationTests.cs - unit tests: a smelter that catches up ends exactly where the game's own loop ends (SIM-17, SIM-18).

using System;
using KyPerformanceAndNetworking.Features.Stations.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class StationTests
{
    [Test]
    public void Run_EndsExactlyWhereTheGameEnds()
    {
        var random = new Random(11);
        for (int round = 0; round < 2000; round++)
        {
            int maxFuel = random.Next(3) == 0 ? 0 : 20;
            int fuelPerProduct = random.Next(1, 5);
            float secondsPerProduct = random.Next(1, 60) + (float)random.NextDouble();
            float power = random.Next(2) == 0 ? 1f : (float)random.NextDouble();
            int seconds = random.Next(0, 3601);
            int ore = random.Next(0, 11);
            float fuel = random.Next(0, 21) + (float)random.NextDouble();
            float progress = (float)(random.NextDouble() * secondsPerProduct);

            var game = new GameLoop { Fuel = fuel, Progress = progress, Ore = ore };
            game.Run(seconds, maxFuel, fuelPerProduct, secondsPerProduct, power);

            var work = new StationCatchUp(maxFuel, fuelPerProduct, secondsPerProduct, power)
            {
                Fuel = fuel, Progress = progress
            };
            int left = seconds;
            int products = 0;
            while (left > 0 && products < ore)
            {
                left -= work.Run(left);
                products += work.Finished ? 1 : 0;
            }

            Assert.That(products, Is.EqualTo(game.Products));
            Assert.That(work.Fuel, Is.EqualTo(game.Fuel));
            Assert.That(work.Progress, Is.EqualTo(game.Progress));
        }
    }

    [Test]
    public void Run_WithoutFuel_UsesUpAllSecondsAndChangesNothing()
    {
        var work = new StationCatchUp(20, 2, 30f, 1f) { Fuel = 0f, Progress = 12f };
        Assert.That(work.Run(3600), Is.EqualTo(3600));
        Assert.That(work.Finished, Is.False);
        Assert.That(work.Progress, Is.EqualTo(12f));
    }

    [Test]
    public void SameContent_ComparesTheBytes()
    {
        byte[] known = { 1, 2, 3 };
        Assert.That(SameContent.Is(known, known), Is.True);
        Assert.That(SameContent.Is(known, new byte[] { 1, 2, 3 }), Is.True);
        Assert.That(SameContent.Is(known, new byte[] { 1, 2, 4 }), Is.False);
        Assert.That(SameContent.Is(known, new byte[] { 1, 2 }), Is.False);
        Assert.That(SameContent.Is(null, known), Is.False);
        Assert.That(SameContent.Is(known, null), Is.False);
    }

    // the sums of the game's loop, written down from its behaviour: one second after the other, stored as floats
    private sealed class GameLoop
    {
        internal float Fuel;
        internal int Ore;
        internal int Products;
        internal float Progress;

        internal void Run(int seconds, int maxFuel, int fuelPerProduct, float secondsPerProduct, float power)
        {
            for (int i = 0; i < seconds; i++)
            {
                if ((maxFuel != 0 && !(Fuel > 0f)) || Ore == 0)
                {
                    continue;
                }

                if (maxFuel > 0)
                {
                    float perFuel = (float)(secondsPerProduct / (float)fuelPerProduct);
                    float fuel = (float)(Fuel - power / perFuel);
                    Fuel = fuel < 0.0001f ? 0f : fuel;
                }

                Progress = (float)(Progress + power);
                if (Progress >= secondsPerProduct)
                {
                    Progress = 0f;
                    Ore--;
                    Products++;
                }
            }
        }
    }
}
