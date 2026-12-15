namespace City.Core;

public static class CityValidator
{
    private static readonly long[] AllowedBlockWidths = { 6_000, 7_000, 8_000 };
    private static readonly long[] AllowedBlockHeights = { 5_000, 6_000, 7_000 };
    private static readonly long[] AllowedBuildingWidths = { 1_200, 1_500, 1_800, 2_100 };
    private static readonly long[] AllowedBuildingHeights = { 1_000, 1_200, 1_400, 1_600 };
    private static readonly int[] AllowedFrontageRatios = { 45, 50, 55 };

    public static CityValidationResult Validate(CityDocument? document)
    {
        var structure = ValidateStructure(document);
        if (!structure.Succeeded)
        {
            return structure;
        }

        var digests = ValidateOriginDigests(document!);
        if (!digests.Succeeded)
        {
            return digests;
        }

        return ValidateGeometry(document!);
    }

    public static CityValidationResult ValidateStructure(CityDocument? document)
    {
        if (document is null)
        {
            return InvalidDocument("/", "The City document is missing.");
        }

        var origin = document.Origin;
        if (origin is null || origin.GeneratorId is null || origin.RulesId is null || origin.RulesSha256 is null || origin.RequestSha256 is null)
        {
            return InvalidDocument("/city/origin", "The generation origin is incomplete.");
        }

        if (!StringComparer.Ordinal.Equals(origin.GeneratorId, CityContract.GeneratorId) ||
            origin.GeneratorVersion != CityContract.GeneratorVersion ||
            !StringComparer.Ordinal.Equals(origin.RulesId, CityContract.RulesId))
        {
            return CityValidationResult.Failure("city.unsupported-generator", "/city/origin", "The generator identity or rules version is unsupported.");
        }

        if (!StringComparer.Ordinal.Equals(document.DocumentId, CityContract.DocumentId(origin.Seed)))
        {
            return InvalidDocument("/city/documentId", "The document ID does not match its canonical seed identity.");
        }

        if (document.Intersections.Count != 9 || document.Streets.Count != 12 || document.Blocks.Count != 4 || document.Lots.Count != 16 || document.Buildings.Count != 16)
        {
            return InvalidDocument("/city", "Entity counts do not match the closed City v1 schema.");
        }

        var intersectionIds = new HashSet<string>(StringComparer.Ordinal);
        for (var row = 0; row < 3; row++)
        {
            for (var column = 0; column < 3; column++)
            {
                var id = CityIds.Intersection(row, column);
                if (!TryFind(document.Intersections, id, static item => item.Id, out _ , out var error))
                {
                    return error;
                }

                intersectionIds.Add(id);
            }
        }

        if (intersectionIds.Count != document.Intersections.Count)
        {
            return InvalidDocument("/city/intersections", "Intersection IDs are duplicated or outside the required set.");
        }

        var expectedStreets = new Dictionary<string, (string fromId, string toId)>(StringComparer.Ordinal);
        for (var row = 0; row < 3; row++)
        {
            for (var column = 0; column < 2; column++)
            {
                expectedStreets.Add(CityIds.Horizontal(row, column), (CityIds.Intersection(row, column), CityIds.Intersection(row, column + 1)));
            }
        }

        for (var row = 0; row < 2; row++)
        {
            for (var column = 0; column < 3; column++)
            {
                expectedStreets.Add(CityIds.Vertical(row, column), (CityIds.Intersection(row, column), CityIds.Intersection(row + 1, column)));
            }
        }

        var streetIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var street in document.Streets)
        {
            if (street is null || street.Id is null || !expectedStreets.TryGetValue(street.Id, out var expected) ||
                !StringComparer.Ordinal.Equals(street.FromId, expected.fromId) ||
                !StringComparer.Ordinal.Equals(street.ToId, expected.toId) ||
                !streetIds.Add(street.Id))
            {
                return InvalidDocument("/city/streets", "Street IDs, endpoint references, or uniqueness are invalid.");
            }
        }

        if (streetIds.Count != expectedStreets.Count)
        {
            return InvalidDocument("/city/streets", "The required street set is incomplete.");
        }

        var blockIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var block in document.Blocks)
        {
            if (block is null || block.Id is null || !TryParseBlockId(block.Id, out var row, out var column) || !blockIds.Add(block.Id))
            {
                return InvalidDocument("/city/blocks", "Block IDs are invalid or duplicated.");
            }

            if (!StringComparer.Ordinal.Equals(block.Id, CityIds.Block(row, column)) ||
                !StringComparer.Ordinal.Equals(block.SouthStreetId, CityIds.Horizontal(row, column)) ||
                !StringComparer.Ordinal.Equals(block.NorthStreetId, CityIds.Horizontal(row + 1, column)) ||
                !StringComparer.Ordinal.Equals(block.WestStreetId, CityIds.Vertical(row, column)) ||
                !StringComparer.Ordinal.Equals(block.EastStreetId, CityIds.Vertical(row, column + 1)))
            {
                return InvalidDocument("/city/blocks/" + block.Id, "Block identity or street references are invalid.");
            }
        }

        if (blockIds.Count != 4)
        {
            return InvalidDocument("/city/blocks", "The required block set is incomplete.");
        }

        var lotIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var lot in document.Lots)
        {
            if (lot is null || lot.Id is null || !TryParseLotId(lot.Id, out var row, out var column, out var band, out var lotIndex) || !lotIds.Add(lot.Id))
            {
                return InvalidDocument("/city/lots", "Lot IDs are invalid or duplicated.");
            }

            var expectedBlockId = CityIds.Block(row, column);
            var expectedStreetId = band == 0 ? CityIds.Horizontal(row, column) : CityIds.Horizontal(row + 1, column);
            if (!StringComparer.Ordinal.Equals(lot.Id, CityIds.Lot(row, column, band, lotIndex)) ||
                !StringComparer.Ordinal.Equals(lot.BlockId, expectedBlockId) ||
                !StringComparer.Ordinal.Equals(lot.FrontStreetId, expectedStreetId))
            {
                return InvalidDocument("/city/lots/" + lot.Id, "Lot identity, block, or frontage reference is invalid.");
            }
        }

        if (lotIds.Count != 16)
        {
            return InvalidDocument("/city/lots", "The required lot set is incomplete.");
        }

        var buildingIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var building in document.Buildings)
        {
            if (building is null || building.Id is null || !TryParseBuildingId(building.Id, out var row, out var column, out var band, out var lotIndex) || !buildingIds.Add(building.Id))
            {
                return InvalidDocument("/city/buildings", "Building IDs are invalid or duplicated.");
            }

            var expectedLotId = CityIds.Lot(row, column, band, lotIndex);
            if (!StringComparer.Ordinal.Equals(building.Id, CityIds.Building(row, column, band, lotIndex)) ||
                !StringComparer.Ordinal.Equals(building.LotId, expectedLotId))
            {
                return InvalidDocument("/city/buildings/" + building.Id, "Building identity or lot reference is invalid.");
            }
        }

        if (buildingIds.Count != 16)
        {
            return InvalidDocument("/city/buildings", "The required building set is incomplete.");
        }

        return CityValidationResult.Success();
    }

    public static CityValidationResult ValidateOriginDigests(CityDocument document)
    {
        var origin = document.Origin!;
        if (!StringComparer.Ordinal.Equals(origin.RulesSha256, CityContract.ExpectedRulesSha256))
        {
            return CityValidationResult.Failure("city.digest-mismatch", "/city/origin/rulesSha256", "The rules manifest digest does not match rules-v1.");
        }

        if (!StringComparer.Ordinal.Equals(origin.RequestSha256, CityContract.ComputeRequestSha256(origin.Seed)))
        {
            return CityValidationResult.Failure("city.digest-mismatch", "/city/origin/requestSha256", "The request digest does not match the recorded generator inputs.");
        }

        return CityValidationResult.Success();
    }

    public static CityValidationResult ValidateGeometry(CityDocument document)
    {
        try
        {
            var intersections = document.Intersections.ToDictionary(item => item.Id!, StringComparer.Ordinal);
            var x = new long[3];
            var y = new long[3];
            for (var column = 0; column < 3; column++)
            {
                x[column] = intersections[CityIds.Intersection(0, column)].X;
            }

            for (var row = 0; row < 3; row++)
            {
                y[row] = intersections[CityIds.Intersection(row, 0)].Y;
            }

            if (x[0] != 400 || y[0] != 400 || !StrictlyIncreasing(x) || !StrictlyIncreasing(y))
            {
                return InvalidGeometry("/city/intersections", "The grid origin and increasing axes are invalid.");
            }

            for (var column = 0; column < 2; column++)
            {
                var width = checked(x[column + 1] - x[column] - 800);
                if (!Contains(AllowedBlockWidths, width))
                {
                    return InvalidGeometry("/city/intersections", "A block width is outside the discrete rules-v1 set.");
                }
            }

            for (var row = 0; row < 2; row++)
            {
                var height = checked(y[row + 1] - y[row] - 800);
                if (!Contains(AllowedBlockHeights, height))
                {
                    return InvalidGeometry("/city/intersections", "A block height is outside the discrete rules-v1 set.");
                }
            }

            for (var row = 0; row < 3; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    var point = intersections[CityIds.Intersection(row, column)];
                    if (point.X != x[column] || point.Y != y[row])
                    {
                        return InvalidGeometry("/city/intersections/" + point.Id, "Intersections do not form the required Cartesian grid.");
                    }
                }
            }

            var streets = document.Streets.ToDictionary(item => item.Id!, StringComparer.Ordinal);
            foreach (var street in streets.Values)
            {
                var from = intersections[street.FromId!];
                var to = intersections[street.ToId!];
                if (street.Id!.StartsWith("h-", StringComparison.Ordinal))
                {
                    if (from.Y != to.Y || to.X <= from.X)
                    {
                        return InvalidGeometry("/city/streets/" + street.Id, "A horizontal street is not a positive west-to-east segment.");
                    }
                }
                else if (from.X != to.X || to.Y <= from.Y)
                {
                    return InvalidGeometry("/city/streets/" + street.Id, "A vertical street is not a positive south-to-north segment.");
                }
            }

            var blocks = document.Blocks.ToDictionary(item => item.Id!, StringComparer.Ordinal);
            var lots = document.Lots.ToDictionary(item => item.Id!, StringComparer.Ordinal);
            var buildings = document.Buildings.ToDictionary(item => item.Id!, StringComparer.Ordinal);
            for (var row = 0; row < 2; row++)
            {
                for (var column = 0; column < 2; column++)
                {
                    var blockId = CityIds.Block(row, column);
                    var block = blocks[blockId];
                    var xMin = checked(x[column] + 400);
                    var xMax = checked(x[column + 1] - 400);
                    var yMin = checked(y[row] + 400);
                    var yMax = checked(y[row + 1] - 400);
                    if (block.Rect != new CityRect(xMin, yMin, xMax, yMax) || !block.Rect.TryGetDimensions(out var blockWidth, out var blockHeight))
                    {
                        return InvalidGeometry("/city/blocks/" + blockId, "A block rectangle does not match its street faces.");
                    }

                    if (!Contains(AllowedBlockWidths, blockWidth) || !Contains(AllowedBlockHeights, blockHeight))
                    {
                        return InvalidGeometry("/city/blocks/" + blockId, "A block has a disallowed width or height.");
                    }

                    var middleY = checked(yMin + blockHeight / 2);
                    for (var band = 0; band < 2; band++)
                    {
                        var lotX0 = CityIds.Lot(row, column, band, 0);
                        var lotX1 = CityIds.Lot(row, column, band, 1);
                        var cut = lots[lotX0].Rect.XMax;
                        if (cut != lots[lotX1].Rect.XMin || cut <= xMin || cut >= xMax)
                        {
                            return InvalidGeometry("/city/lots/" + lotX0, "The lot frontage cut is not a positive complete partition.");
                        }

                        var frontageNumerator = checked(100L * checked(cut - xMin));
                        var frontageValid = false;
                        foreach (var ratio in AllowedFrontageRatios)
                        {
                            if (frontageNumerator == checked((long)ratio * blockWidth))
                            {
                                frontageValid = true;
                                break;
                            }
                        }

                        if (!frontageValid)
                        {
                            return InvalidGeometry("/city/lots/" + lotX0, "The lot cut is not an exact allowed frontage ratio.");
                        }

                        var bandMinY = band == 0 ? yMin : middleY;
                        var bandMaxY = band == 0 ? middleY : yMax;
                        var expectedFront = band == 0 ? CityIds.Horizontal(row, column) : CityIds.Horizontal(row + 1, column);
                        for (var lotIndex = 0; lotIndex < 2; lotIndex++)
                        {
                            var lotId = CityIds.Lot(row, column, band, lotIndex);
                            var lot = lots[lotId];
                            var expectedXMin = lotIndex == 0 ? xMin : cut;
                            var expectedXMax = lotIndex == 0 ? cut : xMax;
                            var expectedRect = new CityRect(expectedXMin, bandMinY, expectedXMax, bandMaxY);
                            if (lot.Rect != expectedRect || !lot.Rect.TryGetDimensions(out var lotWidth, out var lotHeight) || lotWidth <= 0 || lotHeight <= 0)
                            {
                                return InvalidGeometry("/city/lots/" + lotId, "Lots do not form the required two-band, two-lot partition.");
                            }

                            if (!StringComparer.Ordinal.Equals(lot.FrontStreetId, expectedFront))
                            {
                                return InvalidGeometry("/city/lots/" + lotId, "A lot does not front the correct south or north street.");
                            }

                            var building = buildings[CityIds.Building(row, column, band, lotIndex)];
                            if (!building.Rect.TryGetDimensions(out var buildingWidth, out var buildingHeight) ||
                                !Contains(AllowedBuildingWidths, buildingWidth) ||
                                !Contains(AllowedBuildingHeights, buildingHeight))
                            {
                                return InvalidGeometry("/city/buildings/" + building.Id, "A footprint has invalid dimensions.");
                            }

                            var insetXMin = checked(lot.Rect.XMin + 300);
                            var insetXMax = checked(lot.Rect.XMax - 300);
                            var insetYMin = band == 0 ? checked(lot.Rect.YMin + 500) : checked(lot.Rect.YMin + 300);
                            var insetYMax = band == 0 ? checked(lot.Rect.YMax - 300) : checked(lot.Rect.YMax - 500);
                            if (building.Rect.XMin < insetXMin || building.Rect.XMax > insetXMax ||
                                building.Rect.YMin < insetYMin || building.Rect.YMax > insetYMax)
                            {
                                return InvalidGeometry("/city/buildings/" + building.Id, "A footprint violates a front, rear, or lateral setback.");
                            }
                        }
                    }
                }
            }

            return CityValidationResult.Success();
        }
        catch (OverflowException)
        {
            return InvalidGeometry("/city", "Checked City geometry validation arithmetic overflowed.");
        }
    }

    private static bool StrictlyIncreasing(long[] values) =>
        values[0] < values[1] && values[1] < values[2];

    private static bool Contains(long[] values, long value) =>
        Array.IndexOf(values, value) >= 0;

    private static bool TryFind<T>(IReadOnlyList<T> values, string expectedId, Func<T, string?> idSelector, out T? found, out CityValidationResult error)
    {
        found = default;
        error = CityValidationResult.Success();
        var matches = 0;
        foreach (var item in values)
        {
            if (item is null)
            {
                error = InvalidDocument("/city", "An entity is null.");
                return false;
            }

            if (StringComparer.Ordinal.Equals(idSelector(item), expectedId))
            {
                found = item;
                matches++;
            }
        }

        if (matches == 1)
        {
            return true;
        }

        error = InvalidDocument("/city/intersections", matches == 0 ? "A required intersection is missing." : "An intersection ID is duplicated.");
        return false;
    }

    private static bool TryParseBlockId(string id, out int row, out int column)
    {
        row = -1;
        column = -1;
        for (var candidateRow = 0; candidateRow < 2; candidateRow++)
        {
            for (var candidateColumn = 0; candidateColumn < 2; candidateColumn++)
            {
                if (StringComparer.Ordinal.Equals(id, CityIds.Block(candidateRow, candidateColumn)))
                {
                    row = candidateRow;
                    column = candidateColumn;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryParseLotId(string id, out int row, out int column, out int band, out int lotIndex)
    {
        row = -1;
        column = -1;
        band = -1;
        lotIndex = -1;
        for (var candidateRow = 0; candidateRow < 2; candidateRow++)
        {
            for (var candidateColumn = 0; candidateColumn < 2; candidateColumn++)
            {
                for (var candidateBand = 0; candidateBand < 2; candidateBand++)
                {
                    for (var candidateLot = 0; candidateLot < 2; candidateLot++)
                    {
                        if (StringComparer.Ordinal.Equals(id, CityIds.Lot(candidateRow, candidateColumn, candidateBand, candidateLot)))
                        {
                            row = candidateRow;
                            column = candidateColumn;
                            band = candidateBand;
                            lotIndex = candidateLot;
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private static bool TryParseBuildingId(string id, out int row, out int column, out int band, out int lotIndex)
    {
        row = -1;
        column = -1;
        band = -1;
        lotIndex = -1;
        for (var candidateRow = 0; candidateRow < 2; candidateRow++)
        {
            for (var candidateColumn = 0; candidateColumn < 2; candidateColumn++)
            {
                for (var candidateBand = 0; candidateBand < 2; candidateBand++)
                {
                    for (var candidateLot = 0; candidateLot < 2; candidateLot++)
                    {
                        if (StringComparer.Ordinal.Equals(id, CityIds.Building(candidateRow, candidateColumn, candidateBand, candidateLot)))
                        {
                            row = candidateRow;
                            column = candidateColumn;
                            band = candidateBand;
                            lotIndex = candidateLot;
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private static CityValidationResult InvalidDocument(string pointer, string message) =>
        CityValidationResult.Failure("city.invalid-document", pointer, message);

    private static CityValidationResult InvalidGeometry(string pointer, string message) =>
        CityValidationResult.Failure("city.invalid-geometry", pointer, message);
}
