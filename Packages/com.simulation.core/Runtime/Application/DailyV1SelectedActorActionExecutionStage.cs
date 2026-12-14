using System;
using System.Collections.Generic;

internal delegate void DailyV1SelectedActionDispatchCompletedObserver(
    DailyV1NpcRuntimeOwners actor,
    DailyV1ActionDefinition action,
    DailyV1NpcActionPayloadOwner payload,
    DailyV1SelectedActionDispatchResult dispatch,
    DailyV1SelectedPlannedNpcSaleDispatchFacts plannedNpcSaleFacts);

internal sealed class DailyV1SelectedPlannedNpcSaleDispatchFacts
{
    internal DailyV1NpcRuntimeOwners Seller { get; }
    internal DailyV1NpcRuntimeOwners Buyer { get; }
    internal DailyV1ActionDefinition Action { get; }
    internal DailyV1NpcActionPayloadOwner Payload { get; }
    internal DailyV1SelectedActionDispatchResult Dispatch { get; }
    internal NpcDecisionRecord SaleDecision { get; }
    internal string PlanOriginDecisionId { get; }
    internal long PlanRevisionBefore { get; }
    internal long PlanRevisionAfter { get; }
    internal long MutationEpochBeforeDispatch { get; }
    internal long MutationEpochAfterDispatch { get; }
    internal long ActionSlotClearMutationEpochBefore { get; private set; } = -1L;
    internal long ActionSlotClearMutationEpochAfter { get; private set; } = -1L;
    internal int PlanRemainingBefore { get; }
    internal int PlanRemainingAfter { get; }
    internal long ActionSlotRevisionBefore { get; }
    internal long ActionSlotRevisionAtDispatchEnd { get; }
    internal long SellerInventoryRevisionBefore { get; }
    internal long SellerInventoryRevisionAfter { get; }
    internal long BuyerInventoryRevisionBefore { get; }
    internal long BuyerInventoryRevisionAfter { get; }
    internal long SellerAccountRevisionBefore { get; }
    internal long SellerAccountRevisionAfter { get; }
    internal long BuyerAccountRevisionBefore { get; }
    internal long BuyerAccountRevisionAfter { get; }
    internal int SellerItemAmountBefore { get; }
    internal int SellerItemAmountAfter { get; }
    internal int BuyerItemAmountBefore { get; }
    internal int BuyerItemAmountAfter { get; }
    internal float SellerBalanceBefore { get; }
    internal float SellerBalanceAfter { get; }
    internal float BuyerBalanceBefore { get; }
    internal long MarketRevisionBefore { get; }
    internal long MarketRevisionAfter { get; }
    internal int MarketItemAmountBefore { get; }
    internal int MarketItemAmountAfter { get; }
    internal float BuyerBalanceAfter { get; }

    internal DailyV1SelectedPlannedNpcSaleDispatchFacts(
        DailyV1SelectedPlannedNpcSaleDispatchSnapshot before,
        DailyV1SelectedActionDispatchResult dispatch)
    {
        Seller = before.Seller;
        Buyer = before.Buyer;
        Action = before.Action;
        Payload = before.Payload;
        Dispatch = dispatch;
        SaleDecision = before.SaleDecision;
        PlanOriginDecisionId = before.PlanOriginDecisionId;
        PlanRevisionBefore = before.PlanRevision;
        PlanRevisionAfter = before.Plan.Revision;
        MutationEpochBeforeDispatch = before.MutationEpochBeforeDispatch;
        MutationEpochAfterDispatch = before.ExecutionState.MutationEpochState.CurrentEpoch;
        PlanRemainingBefore = before.PlanRemainingAmount;
        PlanRemainingAfter = before.Plan.RemainingAmount;
        ActionSlotRevisionBefore = before.ActionSlotRevision;
        ActionSlotRevisionAtDispatchEnd = before.Seller.ActionSlot.Revision;
        SellerInventoryRevisionBefore = before.SellerInventoryRevision;
        SellerInventoryRevisionAfter = before.Seller.Inventory.Revision;
        BuyerInventoryRevisionBefore = before.BuyerInventoryRevision;
        BuyerInventoryRevisionAfter = before.Buyer.Inventory.Revision;
        SellerAccountRevisionBefore = before.SellerAccountRevision;
        SellerAccountRevisionAfter = before.Seller.MoneyAccount.Revision;
        BuyerAccountRevisionBefore = before.BuyerAccountRevision;
        BuyerAccountRevisionAfter = before.Buyer.MoneyAccount.Revision;
        SellerItemAmountBefore = before.SellerItemAmount;
        SellerItemAmountAfter = before.Seller.Inventory.GetAmount(before.Item);
        BuyerItemAmountBefore = before.BuyerItemAmount;
        BuyerItemAmountAfter = before.Buyer.Inventory.GetAmount(before.Item);
        SellerBalanceBefore = before.SellerBalance;
        SellerBalanceAfter = before.Seller.MoneyAccount.Balance;
        BuyerBalanceBefore = before.BuyerBalance;
        BuyerBalanceAfter = before.Buyer.MoneyAccount.Balance;
        MarketRevisionBefore = before.MarketRevision;
        MarketRevisionAfter = before.Market.Revision;
        MarketItemAmountBefore = before.MarketItemAmount;
        MarketItemAmountAfter = before.Market.GetAmount(before.Item);
    }

    internal void RecordActionSlotClearMutationEpoch(long before, long after)
    {
        ActionSlotClearMutationEpochBefore = before;
        ActionSlotClearMutationEpochAfter = after;
    }
}

internal sealed class DailyV1SelectedPlannedNpcSaleDispatchSnapshot
{
    internal DailyV1ExecutionBoundaryState ExecutionState { get; }
    internal DailyV1SelectedRuntimeOwnerGraph Graph { get; }
    internal DailyV1CityRuntimeOwners SaleCity { get; }
    internal DailyV1MarketOwner Market { get; }
    internal long MarketRevision { get; }
    internal int MarketItemAmount { get; }
    internal DailyV1NpcRuntimeOwners Seller { get; }
    internal DailyV1NpcRuntimeOwners Buyer { get; }
    internal DailyV1NpcMerchantTradePlanOwner Plan { get; }
    internal DailyV1NpcActionSlotOwner ActionSlot { get; }
    internal DailyV1ActionDefinition Action { get; }
    internal DailyV1NpcActionPayloadOwner Payload { get; }
    internal DailyV1ItemDefinition Item { get; }
    internal NpcDecisionRecord SaleDecision { get; }
    internal string PlanOriginDecisionId { get; }
    internal string PlanOriginCityRuntimeId { get; }
    internal string PlanTargetCityRuntimeId { get; }
    internal int PlanPlannedAmount { get; }
    internal int PlanRemainingAmount { get; }
    internal float PlanPurchasePricePerItem { get; }
    internal int PlanWaitDaysAtDestination { get; }
    internal int PlanPendingTravelDays { get; }
    internal long PlanRevision { get; }
    internal long ActionSlotRevision { get; }
    internal long MutationEpochBeforeDispatch { get; }
    internal DailyV1InventoryOwner SellerInventory { get; }
    internal DailyV1InventoryOwner BuyerInventory { get; }
    internal MoneyAccountRuntime SellerAccount { get; }
    internal MoneyAccountRuntime BuyerAccount { get; }
    internal long SellerInventoryRevision { get; }
    internal long BuyerInventoryRevision { get; }
    internal long SellerAccountRevision { get; }
    internal long BuyerAccountRevision { get; }
    internal int SellerItemAmount { get; }
    internal int BuyerItemAmount { get; }
    internal float SellerBalance { get; }
    internal float BuyerBalance { get; }

    private DailyV1SelectedPlannedNpcSaleDispatchSnapshot(
        DailyV1ExecutionBoundaryState executionState,
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1CityRuntimeOwners saleCity,
        DailyV1NpcRuntimeOwners seller,
        DailyV1NpcRuntimeOwners buyer,
        DailyV1NpcActionSlotOwner actionSlot,
        DailyV1ActionDefinition action,
        DailyV1NpcActionPayloadOwner payload,
        NpcDecisionRecord saleDecision)
    {
        ExecutionState = executionState;
        Graph = graph;
        SaleCity = saleCity;
        Market = saleCity.Market;
        MarketRevision = Market.Revision;
        MarketItemAmount = Market.GetAmount(payload.TargetItem);
        Seller = seller;
        Buyer = buyer;
        Plan = seller.MerchantTradePlan;
        ActionSlot = actionSlot;
        Action = action;
        Payload = payload;
        Item = payload.TargetItem;
        SaleDecision = saleDecision;
        PlanOriginDecisionId = Plan.OriginDecisionId;
        PlanOriginCityRuntimeId = Plan.OriginCityRuntimeId;
        PlanTargetCityRuntimeId = Plan.TargetCityRuntimeId;
        PlanPlannedAmount = Plan.PlannedAmount;
        PlanRemainingAmount = Plan.RemainingAmount;
        PlanPurchasePricePerItem = Plan.PurchasePricePerItem;
        PlanWaitDaysAtDestination = Plan.WaitDaysAtDestination;
        PlanPendingTravelDays = Plan.PendingTravelDays;
        PlanRevision = Plan.Revision;
        ActionSlotRevision = actionSlot.Revision;
        MutationEpochBeforeDispatch = executionState.MutationEpochState.CurrentEpoch;
        SellerInventory = seller.Inventory;
        BuyerInventory = buyer.Inventory;
        SellerAccount = seller.MoneyAccount;
        BuyerAccount = buyer.MoneyAccount;
        SellerInventoryRevision = SellerInventory.Revision;
        BuyerInventoryRevision = BuyerInventory.Revision;
        SellerAccountRevision = SellerAccount.Revision;
        BuyerAccountRevision = BuyerAccount.Revision;
        SellerItemAmount = SellerInventory.GetAmount(Item);
        BuyerItemAmount = BuyerInventory.GetAmount(Item);
        SellerBalance = SellerAccount.Balance;
        BuyerBalance = BuyerAccount.Balance;
    }

    internal static bool TryCreate(
        DailyV1ExecutionBoundaryState executionState,
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners seller,
        DailyV1ActionDefinition action,
        DailyV1NpcActionPayloadOwner payload,
        out DailyV1SelectedPlannedNpcSaleDispatchSnapshot snapshot)
    {
        snapshot = null;
        if (executionState == null || graph == null || seller == null
            || action == null || payload == null
            || !DailyV1CoreSelectedActorTurnExecutionBoundary
                .IsExactCorePlannedNpcSellGoodsPayload(
                    executionState, graph, seller, payload,
                    requireInstalledSlot: true, requireActivePlan: true)
            || !ReferenceEquals(payload.Action, action)
            || !graph.TryGetNpcOwner(payload.TargetNpcRuntimeId,
                out DailyV1NpcRuntimeOwners buyer)
            || buyer == null || ReferenceEquals(seller, buyer)
            || seller.Inventory == null || buyer.Inventory == null
            || seller.MoneyAccount == null || buyer.MoneyAccount == null
            || seller.ActionSlot == null || seller.MerchantTradePlan == null
            || seller.MerchantTradePlan.RemainingAmount <= 0
            || payload.Amount > seller.MerchantTradePlan.RemainingAmount
            || executionState.SelectedDecisionStore == null
            || !executionState.SelectedDecisionStore.TryGetDecision(
                payload.OriginDecisionId, out NpcDecisionRecord decision)
            || decision == null
            || decision.Origin != NpcDecisionOrigin.Autonomous
            || decision.DecisionType != NpcDecisionType.TradeSale
            || !string.Equals(decision.ActorRuntimeId, seller.RuntimeId,
                StringComparison.Ordinal)
            || !string.Equals(decision.ActionDefinitionId, action.DefinitionId,
                StringComparison.Ordinal)
            || decision.TargetRuntimeIds == null
            || decision.TargetRuntimeIds.Count != 1
            || !string.Equals(decision.TargetRuntimeIds[0], buyer.RuntimeId,
                StringComparison.Ordinal)
            || string.Equals(decision.DecisionId,
                seller.MerchantTradePlan.OriginDecisionId, StringComparison.Ordinal))
            return false;

        DailyV1CityRuntimeOwners saleCity = null;
        foreach (DailyV1CityRuntimeOwners candidate in graph.Cities)
            if (candidate != null
                && string.Equals(candidate.RuntimeId,
                    seller.Travel.CurrentCityRuntimeId, StringComparison.Ordinal))
            {
                saleCity = candidate;
                break;
            }
        if (saleCity == null || !graph.ContainsExactCityOwner(saleCity)
            || saleCity.Market == null || saleCity.Counterparty == null
            || !ReferenceEquals(saleCity.Definitions, graph.Definitions)
            || !string.Equals(saleCity.RuntimeId,
                seller.MerchantTradePlan.TargetCityRuntimeId, StringComparison.Ordinal)
            || !string.Equals(buyer.Travel.CurrentCityRuntimeId,
                saleCity.RuntimeId, StringComparison.Ordinal))
            return false;

        snapshot = new DailyV1SelectedPlannedNpcSaleDispatchSnapshot(
            executionState, graph, saleCity, seller, buyer, seller.ActionSlot,
            action, payload, decision);
        return true;
    }

    internal bool IsExactSuccessfulNpcSale(
        DailyV1SelectedActionDispatchResult dispatch)
    {
        DailyV1SelectedNpcTradeCommitResult trade =
            dispatch?.PlannedNpcSale?.Sale?.NpcTrade;
        DailyV1SelectedActionExecutionStage.PlannedNpcSaleResult sale =
            dispatch?.PlannedNpcSale?.Sale;
        if (dispatch?.Kind != DailyV1SelectedActionDispatchKind.PlannedNpcSale
            || !dispatch.ActionRollSucceeded || !dispatch.Succeeded
            || dispatch.PlannedNpcSale?.ActionRollSucceeded != true
            || dispatch.PlannedNpcSale.Succeeded != true
            || sale == null || !sale.Succeeded || !sale.SoldToNpc
            || !sale.PlanTransitioned || sale.Quantity != Payload.Amount
            || sale.Quantity <= 0 || sale.Quantity > PlanRemainingAmount
            || sale.PlanCompleted != (PlanRemainingAmount == sale.Quantity)
            || sale.MarketSale != null
            || trade == null || !trade.Succeeded || trade.PartialCommit
            || trade.Failure != DailyV1SelectedNpcTradeFailure.None
            || trade.BuyerAccountMutationCount != 1
            || trade.SellerAccountMutationCount != 1
            || trade.BuyerInventoryMutationCount != 1
            || trade.SellerInventoryMutationCount != 1
            || !IsNext(Seller.Inventory.Revision, SellerInventoryRevision)
            || !IsNext(Buyer.Inventory.Revision, BuyerInventoryRevision)
            || !IsNext(Seller.MoneyAccount.Revision, SellerAccountRevision)
            || !IsNext(Buyer.MoneyAccount.Revision, BuyerAccountRevision)
            || (long)SellerItemAmount - sale.Quantity
                != Seller.Inventory.GetAmount(Item)
            || (long)BuyerItemAmount + sale.Quantity
                != Buyer.Inventory.GetAmount(Item)
            || !IsFiniteNonNegative(sale.UnitPrice)
            || sale.UnitPrice <= 0f
            || !sale.UnitPrice.Equals(Payload.ExpectedUnitPrice)
            || PlanRevision == long.MaxValue
            || Plan.Revision != PlanRevision + 1L)
            return false;

        float totalPrice = sale.UnitPrice * sale.Quantity;
        if (!IsFiniteNonNegative(totalPrice) || totalPrice <= 0f
            || !IsFiniteNonNegative(SellerAccount.Balance)
            || !IsFiniteNonNegative(BuyerAccount.Balance)
            || Math.Abs((SellerAccount.Balance - SellerBalance) - totalPrice) > 0.001f
            || Math.Abs((BuyerBalance - BuyerAccount.Balance) - totalPrice) > 0.001f)
            return false;

        if (!ReferenceEquals(Seller.MerchantTradePlan, Plan))
            return false;

        if (sale.PlanCompleted)
        {
            DailyV1NpcMerchantTradePlanOwner.CompletedPlannedNpcSaleTransition transition =
                sale.CompletedTransition;
            return transition != null
                && ReferenceEquals(transition.Plan, Plan)
                && ReferenceEquals(transition.Seller, Seller)
                && ReferenceEquals(transition.Buyer, Buyer)
                && ReferenceEquals(transition.Action, Action)
                && ReferenceEquals(transition.Payload, Payload)
                && Plan.IsExactCoreCompletedNpcSaleTransition(transition)
                && IsExactBindingsStillInstalled();
        }

        return sale.CompletedTransition == null
            && Plan.IsActive
            && ReferenceEquals(Plan.ItemDefinition, Item)
            && string.Equals(Plan.OriginCityRuntimeId, PlanOriginCityRuntimeId,
                StringComparison.Ordinal)
            && string.Equals(Plan.TargetCityRuntimeId, PlanTargetCityRuntimeId,
                StringComparison.Ordinal)
            && Plan.PlannedAmount == PlanPlannedAmount
            && Plan.RemainingAmount == PlanRemainingAmount - sale.Quantity
            && Plan.RemainingAmount > 0
            && Plan.PurchasePricePerItem.Equals(PlanPurchasePricePerItem)
            && Plan.WaitDaysAtDestination == 0
            && Plan.PendingTravelDays == PlanPendingTravelDays
            && string.Equals(Plan.OriginDecisionId, PlanOriginDecisionId,
                StringComparison.Ordinal)
            && IsExactBindingsStillInstalled();
    }

    internal bool IsExactPartialSaleReadyToClear(
        DailyV1SelectedActionDispatchResult dispatch) =>
        dispatch?.PlannedNpcSale?.Sale?.PlanCompleted == false
        && IsExactSuccessfulNpcSale(dispatch);

    internal bool IsExactSuccessfulMarketFallbackReadyToClear(
        DailyV1SelectedActionDispatchResult dispatch)
    {
        DailyV1SelectedActionExecutionStage.PlannedNpcSaleResult sale =
            dispatch?.PlannedNpcSale?.Sale;
        DailyV1SelectedNpcTradeCommitResult trade = sale?.NpcTrade;
        DailyV1SelectedOpenMarketSaleExecution marketSale = sale?.MarketSale;
        DailyV1SelectedOpenMarketSalePlan marketPlan = marketSale?.Plan;
        DailyV1SelectedOpenMarketSaleCommitResult marketCommit = marketSale?.Commit;
        DailyV1NpcMerchantTradePlanOwner.CompletedPlannedNpcSaleTransition transition =
            sale?.CompletedTransition;
        if (dispatch?.Kind != DailyV1SelectedActionDispatchKind.PlannedNpcSale
            || !dispatch.ActionRollSucceeded || !dispatch.Succeeded
            || dispatch.PlannedNpcSale?.ActionRollSucceeded != true
            || dispatch.PlannedNpcSale.Succeeded != true
            || sale == null || !sale.Succeeded || sale.SoldToNpc
            || !sale.PlanTransitioned
            || sale.Quantity <= 0 || sale.Quantity > PlanRemainingAmount
            || sale.PlanCompleted != (sale.Quantity == PlanRemainingAmount)
            || sale.Quantity != Payload.Amount
            || marketSale == null || !marketSale.Prepared
            || marketSale.PreparationFailure != DailyV1SelectedOpenMarketSaleFailure.None
            || marketPlan == null || marketCommit == null
            || !marketCommit.Succeeded || marketCommit.PartialCommit
            || marketCommit.Failure != DailyV1SelectedOpenMarketSaleFailure.None
            || marketCommit.AccountMutationCount != 1
            || marketCommit.InventoryMutationCount != 1
            || marketPlan.Quantity != sale.Quantity
            || marketPlan.RequestedQuantity != Payload.Amount
            || !string.Equals(marketPlan.ActorRuntimeId, Seller.RuntimeId,
                StringComparison.Ordinal)
            || !string.Equals(marketPlan.MarketRuntimeId,
                SaleCity.Counterparty.CounterpartyRuntimeId, StringComparison.Ordinal)
            || !string.Equals(marketPlan.ItemDefinitionId, Item.DefinitionId,
                StringComparison.Ordinal)
            || !marketPlan.UnitPrice.Equals(sale.UnitPrice)
            || !marketPlan.TotalPrice.Equals(sale.UnitPrice * sale.Quantity)
            || !IsFiniteNonNegative(sale.UnitPrice) || sale.UnitPrice <= 0f
            || trade == null || trade.Succeeded || trade.PartialCommit
            || !DailyV1SelectedActionExecutionStage.IsCommercialNpcTradeRejection(
                trade.Failure)
            || trade.BuyerAccountMutationCount != 0
            || trade.SellerAccountMutationCount != 0
            || trade.BuyerInventoryMutationCount != 0
            || trade.SellerInventoryMutationCount != 0
            || Buyer.Inventory.Revision != BuyerInventoryRevision
            || Buyer.MoneyAccount.Revision != BuyerAccountRevision
            || Buyer.Inventory.GetAmount(Item) != BuyerItemAmount
            || !Buyer.MoneyAccount.Balance.Equals(BuyerBalance)
            || !ReferenceEquals(Seller.MerchantTradePlan, Plan)
            || PlanRevision == long.MaxValue || Plan.Revision != PlanRevision + 1L
            || !IsNext(Seller.Inventory.Revision, SellerInventoryRevision)
            || !IsNext(Seller.MoneyAccount.Revision, SellerAccountRevision)
            || !IsNext(Market.Revision, MarketRevision)
            || (long)SellerItemAmount - sale.Quantity != Seller.Inventory.GetAmount(Item)
            || (long)MarketItemAmount + sale.Quantity != Market.GetAmount(Item)
            || !IsFiniteNonNegative(Seller.MoneyAccount.Balance)
            || Math.Abs((Seller.MoneyAccount.Balance - SellerBalance)
                - marketPlan.TotalPrice) > 0.001f
            || !IsExactBindingsStillInstalled())
            return false;

        if (sale.PlanCompleted)
            return transition != null
                && ReferenceEquals(transition.Plan, Plan)
                && ReferenceEquals(transition.Seller, Seller)
                && ReferenceEquals(transition.Buyer, Buyer)
                && ReferenceEquals(transition.Action, Action)
                && ReferenceEquals(transition.Payload, Payload)
                && transition.ActionSlotRevision == ActionSlotRevision
                && Plan.IsExactCoreCompletedNpcSaleTransition(transition);

        return transition == null
            && Plan.IsActive
            && Plan.HasData
            && ReferenceEquals(Plan.ItemDefinition, Item)
            && string.Equals(Plan.OriginCityRuntimeId, PlanOriginCityRuntimeId,
                StringComparison.Ordinal)
            && string.Equals(Plan.TargetCityRuntimeId, PlanTargetCityRuntimeId,
                StringComparison.Ordinal)
            && Plan.PlannedAmount == PlanPlannedAmount
            && Plan.RemainingAmount == PlanRemainingAmount - sale.Quantity
            && Plan.RemainingAmount > 0
            && Plan.PurchasePricePerItem.Equals(PlanPurchasePricePerItem)
            && Plan.WaitDaysAtDestination == PlanWaitDaysAtDestination
            && Plan.PendingTravelDays == PlanPendingTravelDays
            && string.Equals(Plan.OriginDecisionId, PlanOriginDecisionId,
                StringComparison.Ordinal);
    }
    internal DailyV1SelectedPlannedNpcSaleDispatchFacts CaptureFacts(
        DailyV1SelectedActionDispatchResult dispatch) =>
        new DailyV1SelectedPlannedNpcSaleDispatchFacts(this, dispatch);

    private bool IsExactBindingsStillInstalled()
    {
        return ExecutionState.HasAdmittedSelectedDailyExecution
            && ExecutionState.AdmissionContext?.IsOwnedByCurrentThread() == true
            && ReferenceEquals(ExecutionState.SelectedRuntimeOwnerGraph, Graph)
            && Graph.ContainsExactNpcOwner(Seller)
            && Graph.ContainsExactNpcOwner(Buyer)
            && ReferenceEquals(Seller.Definitions, Graph.Definitions)
            && ReferenceEquals(Buyer.Definitions, Graph.Definitions)
            && ReferenceEquals(Seller.ActionSlot, ActionSlot)
            && ReferenceEquals(Seller.ActionSlot.CurrentAction, Action)
            && ReferenceEquals(Seller.ActionSlot.CurrentPayload, Payload)
            && ActionSlot.Revision == ActionSlotRevision
            && ReferenceEquals(Payload.Action, Action)
            && ReferenceEquals(SellerInventory, Seller.Inventory)
            && ReferenceEquals(BuyerInventory, Buyer.Inventory)
            && ReferenceEquals(SellerAccount, Seller.MoneyAccount)
            && ReferenceEquals(BuyerAccount, Buyer.MoneyAccount)
            && ExecutionState.SelectedDecisionStore.TryGetDecision(
                Payload.OriginDecisionId, out NpcDecisionRecord currentDecision)
            && ReferenceEquals(currentDecision, SaleDecision)
            && DailyV1CoreSelectedActorTurnExecutionBoundary
                .IsExactCorePlannedNpcSellGoodsPayload(
                    ExecutionState, Graph, Seller, Payload,
                    requireInstalledSlot: true,
                    requireActivePlan: Plan.IsActive);
    }

    private static bool IsNext(long current, long before) =>
        before >= 0L && before < long.MaxValue && current == before + 1L;

    private static bool IsFiniteNonNegative(float value) =>
        value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);
}

/// <summary>
/// Core-owned autonomous action lifecycle for a selected Daily-v1 actor.
/// Selection, exact-slot installation, dispatch and post-dispatch status
/// planning are kept in one ordered operation; the host provides only the
/// existing projection, P12 admission/effect and output ports.
/// </summary>
internal static class DailyV1SelectedActorActionExecutionStage
{
    /// <summary>
    /// Resolves an action's authoritative result from the dispatch produced by
    /// Core. A host may publish the matching Unity projection and presentation
    /// message, but it cannot change whether the admitted owner operation
    /// succeeded.
    /// </summary>
    internal static bool TryResolveDispatchOutcome(
        DailyV1SelectedActionDispatchResult dispatch,
        out bool actionSucceeded,
        out NpcActionResultType resultType)
    {
        actionSucceeded = false;
        resultType = default;
        if (dispatch == null
            || !Enum.IsDefined(typeof(DailyV1SelectedActionDispatchKind), dispatch.Kind)
            || (!dispatch.ActionRollSucceeded && dispatch.Succeeded))
            return false;

        bool detailedSuccess;
        switch (dispatch.Kind)
        {
            case DailyV1SelectedActionDispatchKind.Normal:
                detailedSuccess = true;
                break;
            case DailyV1SelectedActionDispatchKind.PlannedNpcSale:
                detailedSuccess = dispatch.PlannedNpcSale?.Succeeded == true
                    && dispatch.PlannedNpcSale.Sale?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.PlannedMarketSale:
                detailedSuccess = dispatch.PlannedMarketSale?.Succeeded == true
                    && dispatch.PlannedMarketSale.Sale?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.OpenMarket:
                detailedSuccess = dispatch.OpenMarket?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.CrossCityBuy:
                detailedSuccess = dispatch.CrossCityBuy?.Purchase?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.SoloTravel:
                detailedSuccess = dispatch.SoloTravel?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.FleeCity:
                detailedSuccess = dispatch.FleeCity?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.GuardArrest:
                detailedSuccess = dispatch.GuardArrest?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.Steal:
                detailedSuccess = dispatch.Steal?.Succeeded == true;
                break;
            case DailyV1SelectedActionDispatchKind.Crime:
                detailedSuccess = dispatch.Crime?.Succeeded == true;
                break;
            default:
                return false;
        }

        if (dispatch.Succeeded && !detailedSuccess)
            return false;

        actionSucceeded = dispatch.ActionRollSucceeded && dispatch.Succeeded;
        resultType = actionSucceeded
            ? NpcActionResultType.Success
            : NpcActionResultType.Failure;
        return true;
    }

    /// <summary>
    /// Identifies a targetless Normal action whose exact Core slot and typed
    /// action-status plan are sufficient for dispatch. Actor status effects
    /// still commit through the Core status owner and the existing host P12
    /// operation boundary; no Unity NpcActionRuntime is needed.
    /// </summary>
    internal static bool IsProjectionIndependentNormalAction(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        DailyV1ActionDefinition action)
    {
        if (!TryGetProjectionIndependentNormalAction(
                graph, actor, action, out DailyV1NpcActionPayloadOwner payload,
                out _, out IReadOnlyList<DailyV1StatusDefinition> targetStatusToRemove,
                out IReadOnlyList<DailyV1StatusDefinition> targetStatusToAdd))
            return false;

        return payload.TargetNpcRuntimeId == null
            && targetStatusToRemove.Count == 0
            && targetStatusToAdd.Count == 0;
    }

    /// <summary>
    /// Identifies a Normal action whose target is the exact admitted Core NPC
    /// owner named by its slot payload. This permits the existing Core target
    /// status plan to execute without requiring a Unity action projection.
    /// </summary>
    internal static bool IsProjectionIndependentNormalActionForExactTarget(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        DailyV1ActionDefinition action,
        DailyV1NpcRuntimeOwners target)
    {
        if (target == null
            || !TryGetProjectionIndependentNormalAction(
                graph, actor, action, out DailyV1NpcActionPayloadOwner payload,
                out _, out IReadOnlyList<DailyV1StatusDefinition> targetStatusToRemove,
                out IReadOnlyList<DailyV1StatusDefinition> targetStatusToAdd))
            return false;

        return graph.ContainsExactNpcOwner(target)
            && ReferenceEquals(target.Definitions, graph.Definitions)
            && string.Equals(payload.TargetNpcRuntimeId, target.RuntimeId, StringComparison.Ordinal)
            && (targetStatusToRemove.Count > 0 || targetStatusToAdd.Count > 0);
    }

    private static bool TryGetProjectionIndependentNormalAction(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        DailyV1ActionDefinition action,
        out DailyV1NpcActionPayloadOwner payload,
        out IReadOnlyList<DailyV1StatusDefinition> actorStatusToRemove,
        out IReadOnlyList<DailyV1StatusDefinition> targetStatusToRemove,
        out IReadOnlyList<DailyV1StatusDefinition> targetStatusToAdd)
    {
        payload = null;
        actorStatusToRemove = null;
        targetStatusToRemove = null;
        targetStatusToAdd = null;
        if (graph == null || actor == null || action == null
            || !graph.ContainsExactNpcOwner(actor)
            || !ReferenceEquals(actor.Definitions, graph.Definitions)
            || actor.ActionSlot == null
            || !ReferenceEquals(actor.ActionSlot.CurrentAction, action)
            || !graph.Definitions.Actions.TryGetValue(
                action.DefinitionId, out DailyV1ActionDefinition admittedAction)
            || !ReferenceEquals(action, admittedAction)
            || action.Values.actionType?.Value != DailyV1NpcDefinitionRules.NormalActionTypeValue
            || !DailyV1SelectedNpcActionDecisionStage.IsEnabledForRuntime(
                graph.Definitions, action)
            || !DailyV1NpcDefinitionRules.TryGetActionStatusChanges(
                graph.Definitions, action,
                out _,
                out actorStatusToRemove,
                out targetStatusToRemove,
                out targetStatusToAdd))
            return false;

        payload = actor.ActionSlot.CurrentPayload;
        return payload != null
            && ReferenceEquals(payload.Action, action)
            && payload.TargetCityRuntimeId == null
            && payload.TargetItem == null
            && payload.Amount == 0
            && payload.ExpectedUnitPrice == 0f
            && payload.TravelReason == NpcTravelReason.None
            && payload.ExpectedNetValue == 0f
            && payload.CommercialDecisionEvidence == null
            && payload.CommercialScoutingEvidence == null;
    }

    private static bool TryGetActionProjectionBoundary(
        DailyV1NpcRuntimeOwners actor,
        IDailyV1SelectedActorActionExecutionBoundary boundary,
        out IDailyV1SelectedActionProjectionBoundary projectionBoundary)
    {
        projectionBoundary = null;
        if (boundary == null) return false;
        if (!boundary.RequiresActionProjection) return true;
        return boundary.TryCreateActionProjectionBoundary(actor, out projectionBoundary)
            && projectionBoundary != null;
    }

    internal static bool TryExecuteAutonomousAction(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        PersonStore personStore,
        IAuthoritativeRandomSource randomSource,
        long absoluteDay,
        IDailyV1SelectedActorActionExecutionBoundary boundary,
        DailyV1ActorTurnCoreRoots coreRoots = null,
        DailyV1SelectedActionDispatchCompletedObserver dispatchCompletedObserver = null)
    {
        if (coreRoots != null)
        {
            if (!coreRoots.IsBoundToGraph(graph))
                throw new InvalidOperationException(
                    "The selected action received Core decision roots from another owner graph.");
            randomSource = coreRoots.RandomSource;
        }
        if (graph == null || actor == null || personStore == null
            || randomSource == null || boundary == null
            || absoluteDay < 0L
            || !graph.ContainsExactNpcOwner(actor)
            || !ReferenceEquals(graph.Definitions, actor.Definitions)
            || actor.Status == null || actor.ActionSlot == null)
            return false;

        if (!TryGetActionProjectionBoundary(actor, boundary,
                out IDailyV1SelectedActionProjectionBoundary projectionBoundary))
            return true; // A missing required host projection preserves the existing no-action turn.

        if (!DailyV1SelectedNpcActionDecisionStage.TryResolveConfiguredActions(
                graph.Definitions, out IReadOnlyList<DailyV1ActionDefinition> availableActions)
            || availableActions == null)
            return false;

        foreach (DailyV1ActionDefinition configuredAction in availableActions)
        {
            if (configuredAction == null
                || !graph.Definitions.Actions.TryGetValue(
                    configuredAction.DefinitionId, out DailyV1ActionDefinition admittedAction)
                || !ReferenceEquals(configuredAction, admittedAction))
                return false;
        }

        if (!DailyV1SelectedNpcActionDecisionStage.TryChoose(
                graph, actor, availableActions, actor.Status.Statuses,
                absoluteDay, randomSource,
                out DailyV1NpcActionCandidate selected, personStore, projectionBoundary))
            return false;

        // Preserve the legacy no-selection clear and the exact decision-record,
        // origin-id, P12 admission, Core slot and Unity projection ordering.
        if (selected == null)
        {
            if (!TryClearCurrentAction(graph, actor, boundary)) return false;
        }
        else
        {
            if (!TryCommitSelectedActionSlot(
                    graph, actor, selected, projectionBoundary, NpcDecisionOrigin.Autonomous,
                    absoluteDay, boundary, coreRoots))
                throw new InvalidOperationException(
                    "The exact selected Daily-v1 action could not be installed through its admitted Core owner boundary. P12: "
                    + ((boundary as DailyV1CoreSelectedActorTurnExecutionBoundary)
                        ?.LastActionSlotP12Failure ?? "no rejection detail"));
        }

        DailyV1ActionDefinition action = actor.ActionSlot.CurrentAction;
        if (action == null) return true;

        if (action.Values.actionType?.Value == DailyV1NpcDefinitionRules.SellGoodsActionTypeValue
            && !graph.IsActorAtCurrentCityLocation(actor))
        {
            if (!TryClearCurrentAction(graph, actor, boundary)) return false;
            return true;
        }

        return TryExecuteInstalledAction(
            graph, actor, randomSource, absoluteDay, boundary,
            out _, out _, out _, dispatchCompletedObserver);
    }

    private static bool TryCommitSelectedActionSlot(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        DailyV1NpcActionCandidate selected,
        IDailyV1SelectedActionProjectionBoundary projectionBoundary,
        NpcDecisionOrigin origin,
        long absoluteDay,
        IDailyV1SelectedActorActionExecutionBoundary boundary,
        DailyV1ActorTurnCoreRoots coreRoots)
    {
        DailyV1NpcActionPayloadOwner payload = selected?.PreparedPayload;
        bool requiresActionProjection = boundary?.RequiresActionProjection ?? true;
        if (graph == null || actor == null || selected?.Action == null
            || boundary == null
            || (requiresActionProjection && projectionBoundary == null)
            || !graph.ContainsExactNpcOwner(actor)
            || !ReferenceEquals(graph.Definitions, actor.Definitions))
            return false;
        if (coreRoots != null && !coreRoots.IsBoundToGraph(graph))
            throw new InvalidOperationException(
                "The selected action slot cannot use decision roots from another owner graph.");

        if (payload == null
            && !DailyV1NpcActionPayloadOwner.TryCreate(
                graph.Definitions, selected.Action, null, null, null, 0,
                0f, 1f, NpcTravelReason.None, 0f, null, null, null, null,
                out payload))
            return false;
        selected.PreparedPayload = payload;

        Func<DailyV1NpcActionPayloadOwner, bool> prepareProjection = requiresActionProjection
            ? candidate => ReferenceEquals(candidate, payload)
                && boundary.TryPrepareSelectedActionProjection(
                    actor, selected, projectionBoundary, candidate)
            : null;
        Func<bool> slotAdmission = () => (!requiresActionProjection
                || boundary.CanCommitSelectedActionSlot(actor, payload))
            && CanCommitSelectedActionSlotP12Mutation(graph, actor, boundary);
        RuntimeIdAllocator idAllocator;
        SimulationRecordSequence recordSequence;
        NpcDecisionStore decisionStore;
        bool hasDecisionOwners;
        if (coreRoots != null)
        {
            idAllocator = coreRoots.IdAllocator;
            recordSequence = coreRoots.RecordSequence;
            decisionStore = coreRoots.DecisionStore;
            hasDecisionOwners = true;
        }
        else if (boundary is IDailyV1ActorChoiceExecutionBoundary actorChoiceBoundary)
        {
            hasDecisionOwners = actorChoiceBoundary.TryGetDecisionRecordOwners(
                actor, out idAllocator, out recordSequence, out decisionStore);
        }
        else
        {
            idAllocator = null;
            recordSequence = null;
            decisionStore = null;
            hasDecisionOwners = false;
        }

        bool committed;
        bool existingTravelDecision = selected.Action.Values.actionType?.Value
                == DailyV1NpcDefinitionRules.TravelActionTypeValue
            && !string.IsNullOrWhiteSpace(payload.OriginDecisionId);

        if (!hasDecisionOwners || existingTravelDecision)
        {
            committed = DailyV1DecisionRecordOperation.TryCommitSelectedActionSlotWithExistingIdentity(
                graph, actor, payload, prepareProjection, slotAdmission);
        }
        else
        {
            try
            {
                committed = DailyV1DecisionRecordOperation.TryRecordAndCommitSelectedActionSlot(
                    idAllocator, recordSequence, decisionStore, absoluteDay,
                    graph, actor, payload,
                    DailyV1DecisionRecordOperation.GetDecisionType(selected.Action, payload),
                    origin,
                    prepareProjection, slotAdmission, out _);
            }
            catch (ArgumentException exception)
            {
                boundary.LogSelectedActionDecisionFailure(actor,
                    "Cannot create NPC decision record: " + exception.Message);
                committed = DailyV1DecisionRecordOperation.TryCommitSelectedActionSlotWithExistingIdentity(
                    graph, actor, payload, prepareProjection, slotAdmission);
            }
            catch (InvalidOperationException exception)
            {
                boundary.LogSelectedActionDecisionFailure(actor,
                    "Cannot allocate NPC decision record identity: " + exception.Message);
                committed = DailyV1DecisionRecordOperation.TryCommitSelectedActionSlotWithExistingIdentity(
                    graph, actor, payload, prepareProjection, slotAdmission);
            }
        }

        if (!committed)
        {
            if (requiresActionProjection)
                boundary.CancelPreparedSelectedActionProjection(actor, payload);
            return false;
        }

        if (requiresActionProjection
            && !boundary.TryPublishSelectedActionProjection(actor, payload))
        {
            boundary.CancelPreparedSelectedActionProjection(actor, payload);
            throw new InvalidOperationException(
                "The selected action owner slot committed but its exact host projection could not be published.");
        }
        NotifySelectedActionSlotP12MutationCommitted(graph, actor, boundary);
        return true;
    }

    /// <summary>
    /// Clears the exact selected Core action slot before its Unity projection.
    /// The host admits and publishes the compatibility object; it does not own
    /// the action-slot mutation or revision.
    /// </summary>
    internal static bool TryClearCurrentAction(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        IDailyV1SelectedActorActionExecutionBoundary boundary,
        Func<bool> additionalCommitAdmission = null)
    {
        DailyV1NpcActionSlotOwner slot = actor?.ActionSlot;
        if (graph == null || actor == null || boundary == null
            || !graph.ContainsExactNpcOwner(actor)
            || !ReferenceEquals(graph.Definitions, actor.Definitions)
            || slot == null)
            return false;

        if (slot.CurrentAction == null) return slot.CurrentPayload == null;
        bool requiresActionProjection = boundary.RequiresActionProjection;
        if (slot.CurrentPayload == null
            || (requiresActionProjection
                && !boundary.TryPrepareCurrentActionClearProjection(actor)))
            return false;

        if (!graph.TryCommitCurrentActionSlot(actor, null, null,
                () => (!requiresActionProjection
                        || boundary.CanCommitCurrentActionClear(actor))
                    && CanCommitSelectedActionSlotP12Mutation(graph, actor, boundary)
                    && (additionalCommitAdmission == null
                        || additionalCommitAdmission())))
        {
            if (requiresActionProjection)
                boundary.CancelPreparedCurrentActionClearProjection(actor);
            return false;
        }

        if (requiresActionProjection
            && !boundary.TryPublishCurrentActionClearProjection(actor))
            throw new InvalidOperationException(
                "A committed selected Core action clear could not publish its host projection.");
        NotifySelectedActionSlotP12MutationCommitted(graph, actor, boundary);
        return true;
    }

    private static bool CanCommitSelectedActionSlotP12Mutation(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        IDailyV1SelectedActorActionExecutionBoundary boundary)
    {
        return !(boundary is IDailyV1SelectedActionSlotP12MutationBoundary p12Boundary)
            || !p12Boundary.OwnsSelectedActionSlotP12Mutation
            || p12Boundary.CanCommitSelectedActionSlotP12Mutation(graph, actor);
    }

    internal static void NotifySelectedActionSlotP12MutationCommitted(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        IDailyV1SelectedActorActionExecutionBoundary boundary)
    {
        if (!(boundary is IDailyV1SelectedActionSlotP12MutationBoundary p12Boundary)
            || !p12Boundary.OwnsSelectedActionSlotP12Mutation)
            return;

        string sectionId = DailyV1SelectedOwnerSectionCensusContract.NpcCurrentActionPrefix
            + actor.RuntimeId;
        long revision = actor.ActionSlot?.Revision ?? -1L;
        if (!p12Boundary.NotifySelectedActionSlotP12MutationCommitted(
                graph, actor, sectionId, revision))
        {
            string diagnostic = boundary is DailyV1CoreSelectedActorTurnExecutionBoundary coreBoundary
                ? coreBoundary.LastActionSlotP12Failure
                : null;
            throw new InvalidOperationException(
                "A committed selected Core action-slot mutation could not publish its exact P12 owner-section invalidation."
                + (string.IsNullOrWhiteSpace(diagnostic)
                    ? " Boundary=" + (boundary?.GetType().FullName ?? "null")
                    : " " + diagnostic));
        }
    }

    internal static void ProcessScheduledRequestAction(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        ScheduledDirective directive,
        IAuthoritativeRandomSource randomSource,
        long absoluteDay,
        IDailyV1SelectedActorActionExecutionBoundary boundary,
        DailyV1ActorTurnCoreRoots coreRoots = null)
    {
        const string incompatibleReason =
            "Actor is not in a compatible state for the requested action.";
        if (coreRoots != null)
        {
            if (!coreRoots.IsBoundToGraph(graph))
                throw new InvalidOperationException(
                    "The scheduled selected action received Core decision roots from another owner graph.");
            randomSource = coreRoots.RandomSource;
        }
        if (graph == null || actor == null || directive == null
            || randomSource == null || boundary == null || absoluteDay < 0L
            || !graph.ContainsExactNpcOwner(actor)
            || !ReferenceEquals(graph.Definitions, actor.Definitions)
            || !string.Equals(directive.ActorRuntimeId, actor.RuntimeId, StringComparison.Ordinal))
            throw new InvalidOperationException(
                "The scheduled Daily-v1 action did not target its exact admitted actor owner.");

        if (!TryClearCurrentAction(graph, actor, boundary))
            throw new InvalidOperationException(
                "The scheduled Daily-v1 action could not clear its exact Core action slot.");
        if (directive.Mode != ScheduledDirectiveMode.RequestAction
            || directive.Operation != ScheduledDirectiveOperation.EscapePrison
            || !graph.Definitions.Actions.TryGetValue(
                directive.ActionDefinitionId, out DailyV1ActionDefinition action)
            || action.Values.actionType?.Value != DailyV1NpcDefinitionRules.EscapePrisonActionTypeValue
            || !DailyV1SelectedNpcActionDecisionStage.IsEnabledForRuntime(
                graph.Definitions, action)
            || !DailyV1NpcDefinitionRules.HasRequiredActionStatuses(
                graph.Definitions, action, actor.Status?.Statuses))
        {
            directive.MarkSkipped(absoluteDay, incompatibleReason);
            return;
        }

        DailyV1NpcActionCandidate requested = new DailyV1NpcActionCandidate(action, 0f);
        if (!TryGetActionProjectionBoundary(actor, boundary,
                out IDailyV1SelectedActionProjectionBoundary projectionBoundary)
            || !DailyV1CrimeActionPlanning.TryPrepareSelectedEscapePrison(
                graph, actor, requested)
            || requested.PreparedPayload == null)
        {
            directive.MarkSkipped(absoluteDay, incompatibleReason);
            return;
        }

        if (!TryCommitSelectedActionSlot(
                graph, actor, requested, projectionBoundary,
                NpcDecisionOrigin.ScheduledDirective, absoluteDay, boundary, coreRoots))
        {
            directive.MarkSkipped(absoluteDay, incompatibleReason);
            return;
        }

        if (!TryExecuteInstalledAction(
                graph, actor, randomSource, absoluteDay, boundary,
                out bool actionSucceeded,
                out NpcActionResultType? resultType,
                out string resultMessage))
            throw new InvalidOperationException(
                "The scheduled Daily-v1 action could not complete through its exact Core owner graph.");

        if (actionSucceeded && resultType == NpcActionResultType.Success)
        {
            directive.MarkSucceeded(absoluteDay);
            return;
        }

        string failureReason = string.IsNullOrEmpty(resultMessage)
            ? "Requested action was attempted and failed."
            : resultMessage;
        directive.MarkFailed(absoluteDay, failureReason);
    }

    internal static void ProcessScheduledForceOutcome(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        ScheduledDirective directive,
        long absoluteDay,
        IDailyV1SelectedActorActionExecutionBoundary boundary)
    {
        if (graph == null || actor == null || directive == null
            || boundary == null || absoluteDay < 0L
            || !graph.ContainsExactNpcOwner(actor)
            || !ReferenceEquals(graph.Definitions, actor.Definitions)
            || !string.Equals(directive.ActorRuntimeId, actor.RuntimeId, StringComparison.Ordinal))
            throw new InvalidOperationException(
                "The scheduled Daily-v1 forced outcome did not target its exact admitted actor owner.");

        if (!TryClearCurrentAction(graph, actor, boundary))
            throw new InvalidOperationException(
                "The scheduled Daily-v1 outcome could not clear its exact Core action slot.");
        if (directive.Mode != ScheduledDirectiveMode.ForceOutcome
            || directive.Operation != ScheduledDirectiveOperation.EscapePrison
            || graph.JusticeRecordsOwner == null)
        {
            MarkForcedEscapeSkipped(boundary, directive, absoluteDay,
                "Escape domain operation is unavailable.");
            return;
        }

        if (!graph.Definitions.Actions.TryGetValue(
                directive.ActionDefinitionId, out DailyV1ActionDefinition action)
            || action.Values.actionType?.Value != DailyV1NpcDefinitionRules.EscapePrisonActionTypeValue
            || !DailyV1NpcDefinitionRules.IsAdmittedAction(graph.Definitions, action)
            || !DailyV1NpcDefinitionRules.TryGetActionStatusChanges(
                graph.Definitions, action, out _, out _, out _, out _))
        {
            MarkForcedEscapeSkipped(boundary, directive, absoluteDay,
                "Admitted Escape status effects are unavailable.");
            return;
        }

        string arrestedStatusId = graph.Definitions.Configuration?.arrestedStatus;
        if (string.IsNullOrWhiteSpace(arrestedStatusId)
            || !graph.Definitions.Statuses.TryGetValue(
                arrestedStatusId, out DailyV1StatusDefinition arrestedStatus)
            || actor.Status == null || !actor.Status.Contains(arrestedStatus))
        {
            MarkForcedEscapeSkipped(boundary, directive, absoluteDay,
                "Actor is not arrested; escape outcome is incompatible with current state.");
            return;
        }

        if (!graph.TryCreateActionStatusPlan(actor, action, false, null, out _))
        {
            MarkForcedEscapeSkipped(boundary, directive, absoluteDay,
                "Admitted Escape status effects are unavailable.");
            return;
        }

        bool requiresActionProjection = boundary.RequiresActionProjection;
        if (!DailyV1NpcActionPayloadOwner.TryCreate(
                graph.Definitions, action, null, null, null, 0,
                0f, 1f, NpcTravelReason.None, 0f, null, null, null, null,
                out DailyV1NpcActionPayloadOwner forcedPayload)
            || (requiresActionProjection
                && !boundary.TryPrepareForcedOutcomeActionProjection(
                    actor, action, forcedPayload)))
        {
            MarkForcedEscapeSkipped(boundary, directive, absoluteDay,
                "Admitted Escape status effects are unavailable.");
            return;
        }

        if (!graph.TryCommitCurrentActionSlot(actor, action, forcedPayload,
                () => (!requiresActionProjection
                        || boundary.CanCommitSelectedActionSlot(actor, forcedPayload))
                    && CanCommitSelectedActionSlotP12Mutation(graph, actor, boundary)))
        {
            if (requiresActionProjection)
                boundary.CancelPreparedSelectedActionProjection(actor, forcedPayload);
            MarkForcedEscapeSkipped(boundary, directive, absoluteDay,
                "Admitted Escape status effects are unavailable.");
            return;
        }
        if (requiresActionProjection
            && !boundary.TryPublishSelectedActionProjection(actor, forcedPayload))
            throw new InvalidOperationException(
                "A committed forced Escape action could not publish its host projection.");
        NotifySelectedActionSlotP12MutationCommitted(graph, actor, boundary);

        if (!boundary.TryGetForcedEscapeBoundary(actor, action,
                out DailyV1SelectedCrimeActionExecutionStage.ISelectedCrimeActionBoundary crimeBoundary)
            || crimeBoundary == null
            || !boundary.TryGetActionStatusBoundary(actor, null, reuseExistingOperation: true,
                out DailyV1SelectedActionExecutionStage.ISelectedActionStatusOperationBoundary statusBoundary)
            || statusBoundary == null
            || !DailyV1SelectedCrimeActionExecutionStage.TryExecuteForcedEscapeOutcome(
                graph, actor, action, crimeBoundary, statusBoundary, out bool escaped))
            throw new InvalidOperationException(
                "The selected Daily-v1 forced Escape could not execute through its exact admitted Crime/Justice owner boundary.");

        if (!escaped)
        {
            MarkForcedEscapeFailed(directive, absoluteDay,
                "Canonical escape transition rejected the forced outcome.");
            return;
        }

        if (!directive.MarkSucceeded(absoluteDay))
            throw new InvalidOperationException(
                "The scheduled Daily-v1 forced Escape changed owner state but could not commit its terminal directive result.");
    }

    private static void MarkForcedEscapeSkipped(
        IDailyV1SelectedActorActionExecutionBoundary boundary,
        ScheduledDirective directive,
        long absoluteDay,
        string reason)
    {
        if (!directive.MarkSkipped(absoluteDay, reason))
            throw new InvalidOperationException(
                "The selected Daily-v1 forced Escape could not commit its skipped directive result.");
        boundary.LogSkippedDirective(directive, reason);
    }

    private static void MarkForcedEscapeFailed(
        ScheduledDirective directive,
        long absoluteDay,
        string reason)
    {
        if (!directive.MarkFailed(absoluteDay, reason))
            throw new InvalidOperationException(
                "The selected Daily-v1 forced Escape could not commit its failed directive result.");
    }

    /// <summary>
    /// Executes an already-installed exact selected action slot. This is shared
    /// by autonomous turns, actor-choice dispatch and scheduled action requests;
    /// it never selects, replaces, or falls back to a Unity provider.
    /// </summary>
    internal static bool TryExecuteInstalledAction(
        DailyV1SelectedRuntimeOwnerGraph graph,
        DailyV1NpcRuntimeOwners actor,
        IAuthoritativeRandomSource randomSource,
        long absoluteDay,
        IDailyV1SelectedActorActionExecutionBoundary boundary,
        out bool actionSucceeded,
        out NpcActionResultType? resultType,
        out string resultMessage,
        DailyV1SelectedActionDispatchCompletedObserver dispatchCompletedObserver = null)
    {
        actionSucceeded = false;
        resultType = null;
        resultMessage = null;
        if (graph == null || actor == null || randomSource == null
            || boundary == null || absoluteDay < 0L
            || !graph.ContainsExactNpcOwner(actor)
            || !ReferenceEquals(graph.Definitions, actor.Definitions)
            || actor.ActionSlot == null)
            return false;

        DailyV1NpcActionSlotOwner installedSlot = actor.ActionSlot;
        DailyV1ActionDefinition action = installedSlot.CurrentAction;
        if (action == null) return true;
        long installedSlotRevision = installedSlot.Revision;

        if (!DailyV1SelectedNpcActionDecisionStage.IsEnabledForRuntime(
                graph.Definitions, action)
            || !DailyV1NpcDefinitionRules.TryGetActionStatusChanges(
                graph.Definitions, action, out _, out _, out _, out _))
        {
            resultType = NpcActionResultType.Failure;
            return true;
        }

        // Keep the established host logging callback order. For a targetless
        // Normal action the Unity adapter's implementation is a no-op when
        // its optional action projection is absent.
        boundary.LogChosenActionTarget(actor);

        DailyV1NpcActionPayloadOwner payload = actor.ActionSlot.CurrentPayload;
        DailyV1SelectedPlannedNpcSaleDispatchSnapshot plannedNpcSaleSnapshot = null;
        if (boundary is DailyV1CoreSelectedActorTurnExecutionBoundary plannedSaleCoreBoundary
            && plannedSaleCoreBoundary.UsesCoreOnlyActorTurnPath)
            plannedSaleCoreBoundary.TryCapturePlannedNpcSaleDispatchSnapshot(
                actor, action, payload, out plannedNpcSaleSnapshot);
        bool coreOwnedNormalAction = IsProjectionIndependentNormalAction(
            graph, actor, action);
        if (!coreOwnedNormalAction
            && !string.IsNullOrWhiteSpace(payload?.TargetNpcRuntimeId)
            && graph.TryGetNpcOwner(payload.TargetNpcRuntimeId,
                out DailyV1NpcRuntimeOwners selectedTarget))
            coreOwnedNormalAction = IsProjectionIndependentNormalActionForExactTarget(
                graph, actor, action, selectedTarget);

        IDailyV1SelectedActionDispatchBoundary dispatchBoundary = null;
        if (!coreOwnedNormalAction)
        {
            if (!boundary.TryGetDispatchBoundary(actor, out dispatchBoundary)
                || dispatchBoundary == null)
                throw new InvalidOperationException(
                    "No Core owner operation boundary was available for selected action: " + actor.RuntimeId + " / " + action.DefinitionId + " / type=" + (action.Values.actionType?.Value ?? int.MinValue) + ".");
        }

        if (!DailyV1SelectedActionDispatchStage.TryDispatch(
                graph, actor, randomSource, absoluteDay, dispatchBoundary,
                out DailyV1SelectedActionDispatchResult dispatch)
            || dispatch == null)
            throw new InvalidOperationException(
                "The Core action dispatcher rejected selected action: " + actor.RuntimeId + " / " + action.DefinitionId + " / type=" + (action.Values.actionType?.Value ?? int.MinValue) + ".");

        if (!TryResolveDispatchOutcome(
                dispatch, out actionSucceeded, out NpcActionResultType coreResultType))
            throw new InvalidOperationException(
                "Core produced an invalid selected-action dispatch outcome.");
        if (!boundary.TryCompleteDispatch(actor, dispatch, out resultMessage))
            throw new InvalidOperationException(
                "The selected Daily-v1 action projection could not be completed by its host adapter.");
        if (boundary is DailyV1CoreSelectedActorTurnExecutionBoundary coreOnlyPlannedSaleBoundary
            && coreOnlyPlannedSaleBoundary.UsesCoreOnlyActorTurnPath
            && dispatch.Kind == DailyV1SelectedActionDispatchKind.PlannedNpcSale
            && dispatch.ActionRollSucceeded && dispatch.Succeeded
            && dispatch.PlannedNpcSale?.Sale?.SoldToNpc == true
            && (plannedNpcSaleSnapshot == null
                || !plannedNpcSaleSnapshot.IsExactSuccessfulNpcSale(dispatch)))
        {
            throw new InvalidOperationException(
                "The Core-only planned NPC sale did not match its exact transfer and plan transition.");
        }
        resultType = coreResultType;
        DailyV1SelectedPlannedNpcSaleDispatchFacts plannedNpcSaleFacts =
            plannedNpcSaleSnapshot != null
                && dispatch.Kind == DailyV1SelectedActionDispatchKind.PlannedNpcSale
                    ? plannedNpcSaleSnapshot.CaptureFacts(dispatch)
                    : null;
        dispatchCompletedObserver?.Invoke(
            actor, action, payload, dispatch, plannedNpcSaleFacts);

        if (!actionSucceeded) return true;

        DailyV1NpcRuntimeOwners target = null;
        bool targetExpected = !string.IsNullOrWhiteSpace(payload?.TargetNpcRuntimeId);
        if (targetExpected
            && (!graph.TryGetNpcOwner(payload.TargetNpcRuntimeId, out target)
                || !graph.ContainsExactNpcOwner(target)))
            throw new InvalidOperationException(
                "A successful selected action referenced a target outside the exact runtime owner graph.");

        if (!boundary.TryGetActionStatusBoundary(actor, target,
                reuseExistingOperation: false,
                out DailyV1SelectedActionExecutionStage.ISelectedActionStatusOperationBoundary statusBoundary)
            || statusBoundary == null)
        {
            string rejection = boundary
                    is DailyV1CoreSelectedActorTurnExecutionBoundary coreBoundary
                ? coreBoundary.LastActionStatusBoundaryRejection
                : null;
            throw new InvalidOperationException(
                "The selected Daily-v1 action could not bind its exact post-dispatch status-owner boundary"
                + (string.IsNullOrWhiteSpace(rejection) ? "." : ": " + rejection + "."));
        }
        if (!DailyV1SelectedActionExecutionStage.TryApplyActionStatusPlanAfterDispatch(
                true, graph, actor, action, targetExpected, target, statusBoundary,
                out DailyV1SelectedActionStatusPlanResult statusResult))
            throw new InvalidOperationException(
                "The selected Daily-v1 action could not create or execute its admitted post-dispatch status plan.");
        if (statusResult == DailyV1SelectedActionStatusPlanResult.ActorRejected
            || statusResult == DailyV1SelectedActionStatusPlanResult.TargetRejected)
            throw new InvalidOperationException(
                "The selected Daily-v1 post-dispatch status plan rejected its exact owner: "
                + statusResult + ".");

        if (boundary is DailyV1CoreSelectedActorTurnExecutionBoundary coreOnlyBoundary
            && coreOnlyBoundary.UsesCoreOnlyActorTurnPath
            && dispatch.Kind == DailyV1SelectedActionDispatchKind.PlannedNpcSale
            && dispatch.ActionRollSucceeded && dispatch.Succeeded
            && dispatch.PlannedNpcSale?.Sale is DailyV1SelectedActionExecutionStage.PlannedNpcSaleResult sale
            && sale.Succeeded && sale.SoldToNpc && sale.PlanTransitioned
            && !sale.PlanCompleted)
        {
            if (plannedNpcSaleSnapshot == null
                || !plannedNpcSaleSnapshot.IsExactPartialSaleReadyToClear(dispatch))
                throw new InvalidOperationException(
                    "The partial Core planned NPC sale could not bind its exact successful transfer and active plan.");

            long epochBeforeClear = coreOnlyBoundary.CurrentMutationEpoch;
            if (epochBeforeClear < 0L || epochBeforeClear == long.MaxValue
                || installedSlotRevision < 0L || installedSlotRevision == long.MaxValue)
                throw new InvalidOperationException(
                    "The partial Core planned NPC sale has no revision capacity for its action clear.");

            Func<bool> exactPartialSaleAdmission = () =>
                plannedNpcSaleSnapshot.IsExactPartialSaleReadyToClear(dispatch);
            if (!exactPartialSaleAdmission()
                || !TryClearCurrentAction(
                    graph, actor, boundary, exactPartialSaleAdmission)
                || installedSlot.Revision != installedSlotRevision + 1L
                || installedSlot.CurrentAction != null
                || installedSlot.CurrentPayload != null
                || coreOnlyBoundary.CurrentMutationEpoch != epochBeforeClear + 1L)
                throw new InvalidOperationException(
                    "The completed partial Core planned NPC sale could not publish its exact action-slot clear before the daily boundary.");

            plannedNpcSaleFacts?.RecordActionSlotClearMutationEpoch(
                epochBeforeClear, coreOnlyBoundary.CurrentMutationEpoch);
        }

        if (boundary is DailyV1CoreSelectedActorTurnExecutionBoundary completedSaleBoundary
            && completedSaleBoundary.UsesCoreOnlyActorTurnPath
            && dispatch.Kind == DailyV1SelectedActionDispatchKind.PlannedNpcSale
            && dispatch.ActionRollSucceeded && dispatch.Succeeded
            && dispatch.PlannedNpcSale?.Sale is DailyV1SelectedActionExecutionStage.PlannedNpcSaleResult completedSale
            && completedSale.Succeeded && completedSale.SoldToNpc
            && completedSale.PlanCompleted && completedSale.PlanTransitioned
            && completedSale.CompletedTransition is DailyV1NpcMerchantTradePlanOwner.CompletedPlannedNpcSaleTransition transition)
        {
            Func<bool> exactCompletedSaleAdmission = () =>
                ReferenceEquals(actor.ActionSlot, installedSlot)
                && ReferenceEquals(installedSlot.CurrentAction, action)
                && ReferenceEquals(installedSlot.CurrentPayload, payload)
                && installedSlot.Revision == installedSlotRevision
                && transition.ActionSlotRevision == installedSlotRevision
                && installedSlotRevision >= 0L
                && installedSlotRevision < long.MaxValue
                && ReferenceEquals(actor.MerchantTradePlan, transition.Plan)
                && transition.Plan.IsExactCoreCompletedNpcSaleTransition(transition);

            long epochBeforeClear = completedSaleBoundary.CurrentMutationEpoch;
            if (epochBeforeClear < 0L || epochBeforeClear == long.MaxValue
                || installedSlotRevision < 0L || installedSlotRevision == long.MaxValue)
                throw new InvalidOperationException(
                    "The completed Core planned NPC sale has no revision capacity for its action clear.");

            if (!exactCompletedSaleAdmission()
                || !TryClearCurrentAction(
                    graph, actor, boundary, exactCompletedSaleAdmission)
                || installedSlot.Revision != installedSlotRevision + 1L
                || installedSlot.CurrentAction != null
                || installedSlot.CurrentPayload != null
                || completedSaleBoundary.CurrentMutationEpoch != epochBeforeClear + 1L)
                throw new InvalidOperationException(
                    "The completed Core planned NPC sale could not publish its exact action-slot clear before the completed-day boundary.");

            plannedNpcSaleFacts?.RecordActionSlotClearMutationEpoch(
                epochBeforeClear, completedSaleBoundary.CurrentMutationEpoch);
        }

        if (boundary is DailyV1CoreSelectedActorTurnExecutionBoundary marketFallbackBoundary
            && marketFallbackBoundary.UsesCoreOnlyActorTurnPath
            && dispatch.Kind == DailyV1SelectedActionDispatchKind.PlannedNpcSale
            && dispatch.ActionRollSucceeded && dispatch.Succeeded
            && dispatch.PlannedNpcSale?.Sale is DailyV1SelectedActionExecutionStage.PlannedNpcSaleResult marketFallback
            && marketFallback.Succeeded && !marketFallback.SoldToNpc
            && marketFallback.MarketSale != null
            && marketFallback.PlanTransitioned)
        {
            if (plannedNpcSaleSnapshot == null
                || !plannedNpcSaleSnapshot.IsExactSuccessfulMarketFallbackReadyToClear(dispatch))
                throw new InvalidOperationException(
                    "The confirmed Core market fallback could not bind its exact positive transfer and plan transition.");

            long epochBeforeClear = marketFallbackBoundary.CurrentMutationEpoch;
            if (epochBeforeClear < 0L || epochBeforeClear == long.MaxValue
                || installedSlotRevision < 0L || installedSlotRevision == long.MaxValue)
                throw new InvalidOperationException(
                    "The confirmed Core market fallback has no revision capacity for its action clear.");

            Func<bool> exactMarketFallbackAdmission = () =>
                ReferenceEquals(actor.ActionSlot, installedSlot)
                && ReferenceEquals(installedSlot.CurrentAction, action)
                && ReferenceEquals(installedSlot.CurrentPayload, payload)
                && installedSlot.Revision == installedSlotRevision
                && plannedNpcSaleSnapshot.ActionSlotRevision == installedSlotRevision
                && ReferenceEquals(actor.MerchantTradePlan, plannedNpcSaleSnapshot.Plan)
                && plannedNpcSaleSnapshot.IsExactSuccessfulMarketFallbackReadyToClear(dispatch);
            if (!exactMarketFallbackAdmission()
                || !TryClearCurrentAction(
                    graph, actor, boundary, exactMarketFallbackAdmission)
                || installedSlot.Revision != installedSlotRevision + 1L
                || installedSlot.CurrentAction != null
                || installedSlot.CurrentPayload != null
                || marketFallbackBoundary.CurrentMutationEpoch
                    != epochBeforeClear + 1L)
                throw new InvalidOperationException(
                    "The confirmed Core market fallback could not publish its exact action-slot clear before the completed-day boundary.");

            plannedNpcSaleFacts?.RecordActionSlotClearMutationEpoch(
                epochBeforeClear, marketFallbackBoundary.CurrentMutationEpoch);
        }

        return true;
    }
}
