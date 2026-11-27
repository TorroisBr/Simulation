using System.Globalization;

namespace City.Core;

public static class CityGenerator
{
    private const long Modulus = 2_147_483_647;
    private const long SeedModulus = Modulus - 1;

    public static CityGenerationResult TryGenerate(long seed)
    {
        var random = new ParkMiller(seed);
        try
        {
            var x = new long[3];
            var y = new long[3];
            x[0] = 400;
            y[0] = 400;

            var columnWidths = new long[2];
            for (var column = 0; column < 2; column++)
            {
                columnWidths[column] = 6_000 + 1_000L * random.Next(3);
            }

            var rowHeights = new long[2];
            for (var row = 0; row < 2; row++)
            {
                rowHeights[row] = 5_000 + 1_000L * random.Next(3);
            }

            for (var column = 0; column < 2; column++)
            {
                x[column + 1] = checked(x[column] + 800 + columnWidths[column]);
            }

            for (var row = 0; row < 2; row++)
            {
                y[row + 1] = checked(y[row] + 800 + rowHeights[row]);
            }

            var intersections = new List<CityIntersection>(9);
            for (var row = 0; row < 3; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    intersections.Add(new CityIntersection(CityIds.Intersection(row, column), x[column], y[row]));
                }
            }

            var streets = new List<CityStreet>(12);
            for (var row = 0; row < 3; row++)
            {
                for (var column = 0; column < 2; column++)
                {
                    streets.Add(new CityStreet(
                        CityIds.Horizontal(row, column),
                        CityIds.Intersection(row, column),
                        CityIds.Intersection(row, column + 1)));
                }
            }

            for (var row = 0; row < 2; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    streets.Add(new CityStreet(
                        CityIds.Vertical(row, column),
                        CityIds.Intersection(row, column),
                        CityIds.Intersection(row + 1, column)));
                }
            }

            var blocks = new List<CityBlock>(4);
            var lots = new List<CityLot>(16);
            var buildings = new List<CityBuilding>(16);
            for (var row = 0; row < 2; row++)
            {
                for (var column = 0; column < 2; column++)
                {
                    var blockId = CityIds.Block(row, column);
                    var blockXMin = checked(x[column] + 400);
                    var blockXMax = checked(x[column + 1] - 400);
                    var blockYMin = checked(y[row] + 400);
                    var blockYMax = checked(y[row + 1] - 400);
                    var middleY = checked(blockYMin + (blockYMax - blockYMin) / 2);

                    blocks.Add(new CityBlock(
                        blockId,
                        new CityRect(blockXMin, blockYMin, blockXMax, blockYMax),
                        CityIds.Horizontal(row, column),
                        CityIds.Horizontal(row + 1, column),
                        CityIds.Vertical(row, column),
                        CityIds.Vertical(row, column + 1)));

                    for (var band = 0; band < 2; band++)
                    {
                        var frontageRatio = 45 + 5 * random.Next(3);
                        var cutX = checked(blockXMin + ((blockXMax - blockXMin) * frontageRatio) / 100);
                        var bandYMin = band == 0 ? blockYMin : middleY;
                        var bandYMax = band == 0 ? middleY : blockYMax;
                        var frontageStreet = band == 0
                            ? CityIds.Horizontal(row, column)
                            : CityIds.Horizontal(row + 1, column);

                        for (var lotIndex = 0; lotIndex < 2; lotIndex++)
                        {
                            var lotXMin = lotIndex == 0 ? blockXMin : cutX;
                            var lotXMax = lotIndex == 0 ? cutX : blockXMax;
                            var lotId = CityIds.Lot(row, column, band, lotIndex);
                            var lotRect = new CityRect(lotXMin, bandYMin, lotXMax, bandYMax);
                            lots.Add(new CityLot(lotId, blockId, frontageStreet, lotRect));

                            var buildingWidth = 1_200 + 300L * random.Next(4);
                            var buildingHeight = 1_000 + 200L * random.Next(4);
                            var buildableXMin = checked(lotXMin + 300);
                            var buildableXMax = checked(lotXMax - 300);
                            var buildableYMin = band == 0
                                ? checked(bandYMin + 500)
                                : checked(bandYMin + 300);
                            var buildableYMax = band == 0
                                ? checked(bandYMax - 300)
                                : checked(bandYMax - 500);
                            var dxRange = checked((int)(buildableXMax - buildableXMin - buildingWidth + 1));
                            var dyRange = checked((int)(buildableYMax - buildableYMin - buildingHeight + 1));
                            var dx = random.Next(dxRange);
                            var dy = random.Next(dyRange);
                            var buildingRect = new CityRect(
                                checked(buildableXMin + dx),
                                checked(buildableYMin + dy),
                                checked(buildableXMin + dx + buildingWidth),
                                checked(buildableYMin + dy + buildingHeight));
                            buildings.Add(new CityBuilding(CityIds.Building(row, column, band, lotIndex), lotId, buildingRect));
                        }
                    }
                }
            }

            intersections.Sort((left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id));
            streets.Sort((left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id));
            blocks.Sort((left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id));
            lots.Sort((left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id));
            buildings.Sort((left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id));

            var origin = new CityOrigin(
                CityContract.GeneratorId,
                CityContract.GeneratorVersion,
                CityContract.RulesId,
                seed,
                CityContract.ExpectedRulesSha256,
                CityContract.ComputeRequestSha256(seed));
            var document = new CityDocument(
                CityContract.DocumentId(seed),
                origin,
                intersections,
                streets,
                blocks,
                lots,
                buildings);

            var validation = CityValidator.Validate(document);
            if (!validation.Succeeded)
            {
                return CityGenerationResult.Failure(
                    validation.Error!.Code,
                    validation.Error.Pointer,
                    validation.Error.Message,
                    random.DrawCount);
            }

            return CityGenerationResult.Success(document, random.DrawCount);
        }
        catch (OverflowException)
        {
            return CityGenerationResult.Failure("city.invalid-geometry", "/city", "Checked City geometry arithmetic overflowed.", random.DrawCount);
        }
    }

    internal sealed class ParkMiller
    {
        private long _state;

        public ParkMiller(long seed)
        {
            var remainder = seed % SeedModulus;
            if (remainder < 0)
            {
                remainder += SeedModulus;
            }

            _state = 1 + remainder;
        }

        public int DrawCount { get; private set; }
        public long State => _state;

        public int Next(int exclusiveUpperBound)
        {
            if (exclusiveUpperBound <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveUpperBound));
            }

            _state = (_state * 48_271) % Modulus;
            DrawCount++;
            return (int)(_state % exclusiveUpperBound);
        }
    }
}
