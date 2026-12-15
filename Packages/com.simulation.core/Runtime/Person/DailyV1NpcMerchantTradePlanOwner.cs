using System;

/// <summary>
/// Core authority for the selected NPC merchant plan. It retains admitted
/// item identity and stable City ids; Unity's MerchantTradePlanRuntime is only
/// the compatibility projection used by existing gameplay and P12 adapters.
/// </summary>
internal sealed class DailyV1NpcMerchantTradePlanOwner
{
    internal DailyV1EffectiveDefinitions Definitions { get; }
    internal DailyV1ItemDefinition ItemDefinition { get; private set; }
    internal string OriginCityRuntimeId { get; private set; }
    internal string TargetCityRuntimeId { get; private set; }
    internal int PlannedAmount { get; private set; }
    internal int RawRemainingAmount { get; private set; }
    internal float PurchasePricePerItem { get; private set; }
    internal int WaitDaysAtDestination { get; private set; }
    internal int PendingTravelDays { get; private set; }
    internal string OriginDecisionId { get; private set; }
    internal long Revision { get; private set; }
    internal int RemainingAmount => RawRemainingAmount > 0 ? RawRemainingAmount : PlannedAmount;
    internal bool HasData => ItemDefinition != null || OriginCityRuntimeId != null
        || TargetCityRuntimeId != null || PlannedAmount > 0 || RawRemainingAmount > 0;
    internal bool IsActive => ItemDefinition != null && TargetCityRuntimeId != null
        && RemainingAmount > 0;

    /// <summary>
    /// In-memory proof carried only by the dispatch result for one exact Core
    /// planned sale. It is never retained by the plan or persisted in P12.
    /// </summary>
    internal sealed class CompletedPlannedNpcSaleTransition
    {
        internal DailyV1NpcMerchantTradePlanOwner Plan { get; }
        internal DailyV1NpcRuntimeOwners Seller { get; }
        internal DailyV1NpcRuntimeOwners Buyer { get; }
        internal DailyV1ActionDefinition Action { get; }
        internal DailyV1NpcActionPayloadOwner Payload { get; }
        internal DailyV1ItemDefinition Item { get; }
        internal string PlanOriginCityRuntimeId { get; }
        internal string PlanTargetCityRuntimeId { get; }
        internal int PlanPlannedAmount { get; }
        internal int PlanRemainingAmount { get; }
        internal float PlanPurchasePricePerItem { get; }
        internal int PlanWaitDaysAtDestination { get; }
        internal int PlanPendingTravelDays { get; }
        internal string PlanOriginDecisionId { get; }
        internal long AdmittedRevision { get; }
        internal long ResultRevision { get; }
        internal long ActionSlotRevision { get; }
        internal string TargetNpcRuntimeId { get; }
        internal string TargetCityRuntimeId { get; }
        internal int Amount { get; }
        internal float ExpectedUnitPrice { get; }
        internal float SuccessChanceMultiplier { get; }
        internal NpcTravelReason TravelReason { get; }
        internal float ExpectedNetValue { get; }
        internal string OriginDecisionId { get; }
        internal string StableOccurrenceKey { get; }
        internal CommercialDecisionEvidence CommercialDecisionEvidence { get; }
        internal CommercialScoutingEvidence CommercialScoutingEvidence { get; }

        internal CompletedPlannedNpcSaleTransition(
            DailyV1NpcMerchantTradePlanOwner plan,
            DailyV1NpcRuntimeOwners seller,
            DailyV1NpcRuntimeOwners buyer,
            DailyV1ActionDefinition action,
            DailyV1NpcActionPayloadOwner payload)
        {
            Plan = plan;
            Seller = seller;
            Buyer = buyer;
            Action = action;
            Payload = payload;
            Item = plan.ItemDefinition;
            PlanOriginCityRuntimeId = plan.OriginCityRuntimeId;
            PlanTargetCityRuntimeId = plan.TargetCityRuntimeId;
            PlanPlannedAmount = plan.PlannedAmount;
            PlanRemainingAmount = plan.RemainingAmount;
            PlanPurchasePricePerItem = plan.PurchasePricePerItem;
            PlanWaitDaysAtDestination = plan.WaitDaysAtDestination;
            PlanPendingTravelDays = plan.PendingTravelDays;
            PlanOriginDecisionId = plan.OriginDecisionId;
            AdmittedRevision = plan.Revision;
            ResultRevision = plan.Revision + 1L;
            ActionSlotRevision = seller.ActionSlot.Revision;
            TargetNpcRuntimeId = payload.TargetNpcRuntimeId;
            TargetCityRuntimeId = payload.TargetCityRuntimeId;
            Amount = payload.Amount;
            ExpectedUnitPrice = payload.ExpectedUnitPrice;
            SuccessChanceMultiplier = payload.SuccessChanceMultiplier;
            TravelReason = payload.TravelReason;
            ExpectedNetValue = payload.ExpectedNetValue;
            OriginDecisionId = payload.OriginDecisionId;
            StableOccurrenceKey = payload.StableOccurrenceKey;
            CommercialDecisionEvidence = payload.CommercialDecisionEvidence;
            CommercialScoutingEvidence = payload.CommercialScoutingEvidence;
        }
    }

    private DailyV1NpcMerchantTradePlanOwner(DailyV1EffectiveDefinitions definitions)
    {
        Definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
    }

    internal static bool TryCreateInitial(
        DailyV1EffectiveDefinitions definitions,
        out DailyV1NpcMerchantTradePlanOwner owner)
    {
        owner = null;
        if (definitions == null) return false;
        owner = new DailyV1NpcMerchantTradePlanOwner(definitions);
        return true;
    }

    internal static bool TryCreateFromOwnerSnapshot(
        DailyV1EffectiveDefinitions definitions,
        DailyV1ItemDefinition itemDefinition,
        string originCityRuntimeId,
        string targetCityRuntimeId,
        int plannedAmount,
        int rawRemainingAmount,
        float purchasePricePerItem,
        int waitDaysAtDestination,
        int pendingTravelDays,
        string originDecisionId,
        long exactRevision,
        out DailyV1NpcMerchantTradePlanOwner owner)
    {
        owner = null;
        if (!IsValidState(definitions, itemDefinition, originCityRuntimeId,
                targetCityRuntimeId, plannedAmount, rawRemainingAmount,
                purchasePricePerItem, waitDaysAtDestination, pendingTravelDays,
                exactRevision)) return false;

        owner = new DailyV1NpcMerchantTradePlanOwner(definitions);
        owner.InstallFields(itemDefinition, originCityRuntimeId, targetCityRuntimeId,
            plannedAmount, rawRemainingAmount, purchasePricePerItem,
            waitDaysAtDestination, pendingTravelDays, originDecisionId, exactRevision);
        return true;
    }

    internal bool MatchesState(
        DailyV1ItemDefinition itemDefinition,
        string originCityRuntimeId,
        string targetCityRuntimeId,
        int plannedAmount,
        int rawRemainingAmount,
        float purchasePricePerItem,
        int waitDaysAtDestination,
        int pendingTravelDays,
        string originDecisionId)
    {
        return ReferenceEquals(ItemDefinition, itemDefinition)
            && string.Equals(OriginCityRuntimeId, originCityRuntimeId, StringComparison.Ordinal)
            && string.Equals(TargetCityRuntimeId, targetCityRuntimeId, StringComparison.Ordinal)
            && PlannedAmount == plannedAmount
            && RawRemainingAmount == rawRemainingAmount
            && PurchasePricePerItem.Equals(purchasePricePerItem)
            && WaitDaysAtDestination == waitDaysAtDestination
            && PendingTravelDays == pendingTravelDays
            && string.Equals(OriginDecisionId, originDecisionId, StringComparison.Ordinal);
    }

    internal bool CanInstallState(
        DailyV1ItemDefinition itemDefinition,
        string originCityRuntimeId,
        string targetCityRuntimeId,
        int plannedAmount,
        int rawRemainingAmount,
        float purchasePricePerItem,
        int waitDaysAtDestination,
        int pendingTravelDays,
        string originDecisionId)
    {
        if (!IsValidState(Definitions, itemDefinition, originCityRuntimeId,
                targetCityRuntimeId, plannedAmount, rawRemainingAmount,
                purchasePricePerItem, waitDaysAtDestination, pendingTravelDays,
                Revision)) return false;
        return MatchesState(itemDefinition, originCityRuntimeId, targetCityRuntimeId,
                plannedAmount, rawRemainingAmount, purchasePricePerItem,
                waitDaysAtDestination, pendingTravelDays, originDecisionId)
            || Revision < long.MaxValue;
    }

    /// <summary>Installs one already-prepared state and advances its owner revision once.</summary>
    internal bool TryInstallState(
        DailyV1ItemDefinition itemDefinition,
        string originCityRuntimeId,
        string targetCityRuntimeId,
        int plannedAmount,
        int rawRemainingAmount,
        float purchasePricePerItem,
        int waitDaysAtDestination,
        int pendingTravelDays,
        string originDecisionId)
    {
        if (!CanInstallState(itemDefinition, originCityRuntimeId, targetCityRuntimeId,
                plannedAmount, rawRemainingAmount, purchasePricePerItem,
                waitDaysAtDestination, pendingTravelDays, originDecisionId)) return false;
        if (MatchesState(itemDefinition, originCityRuntimeId, targetCityRuntimeId,
                plannedAmount, rawRemainingAmount, purchasePricePerItem,
                waitDaysAtDestination, pendingTravelDays, originDecisionId)) return true;

        InstallFields(itemDefinition, originCityRuntimeId, targetCityRuntimeId,
            plannedAmount, rawRemainingAmount, purchasePricePerItem,
            waitDaysAtDestination, pendingTravelDays, originDecisionId, Revision + 1L);
        return true;
    }

    /// <summary>
    /// Installs an already validated state at an exact revision as part of a
    /// multi-owner transaction. The transaction preflights all values before
    /// applying any owner, so this method performs only field assignment.
    /// </summary>
    internal bool TryInstallPreparedState(
        DailyV1MerchantTradePlanReceiptState state,
        long exactRevision)
    {
        if (state == null || exactRevision < 0L
            || !IsValidState(Definitions, state.Item, state.OriginCityRuntimeId,
                state.TargetCityRuntimeId, state.PlannedAmount,
                state.RawRemainingAmount, state.PurchasePricePerItem,
                state.WaitDaysAtDestination, state.PendingTravelDays,
                exactRevision)) return false;
        InstallFields(state.Item, state.OriginCityRuntimeId,
            state.TargetCityRuntimeId, state.PlannedAmount,
            state.RawRemainingAmount, state.PurchasePricePerItem,
            state.WaitDaysAtDestination, state.PendingTravelDays,
            state.OriginDecisionId, exactRevision);
        return true;
    }

    /// <summary>Applies the established selected-plan sale transition.</summary>
    internal bool CanRegisterSale(int amountSold)
    {
        if (amountSold <= 0) return false;
        int nextRemaining = Math.Max(0, RemainingAmount - amountSold);
        bool completed = nextRemaining <= 0;
        return CanInstallState(
            completed ? null : ItemDefinition,
            completed ? null : OriginCityRuntimeId,
            completed ? null : TargetCityRuntimeId,
            completed ? 0 : PlannedAmount,
            completed ? 0 : nextRemaining,
            completed ? 0f : PurchasePricePerItem,
            0,
            completed ? 0 : PendingTravelDays,
            completed ? null : OriginDecisionId);
    }

    /// <summary>Applies the established selected-plan sale transition.</summary>
    internal bool TryRegisterSale(
        int amountSold,
        Func<bool> preCommitAdmission,
        Action publishCommitted,
        out bool completed) =>
        TryRegisterSale(amountSold, preCommitAdmission, publishCommitted,
            null, out completed);

    /// <summary>
    /// Registers a host-neutral planned NPC sale and binds its completed state
    /// to the exact admitted plan revision and retained action payload.
    /// </summary>
    internal bool TryRegisterCorePlannedNpcSale(
        int amountSold,
        CompletedPlannedNpcSaleTransition transition,
        Action publishCommitted,
        out bool completed) =>
        TryRegisterSale(amountSold, null, publishCommitted, transition, out completed);

    private bool TryRegisterSale(
        int amountSold,
        Func<bool> preCommitAdmission,
        Action publishCommitted,
        CompletedPlannedNpcSaleTransition transition,
        out bool completed)
    {
        completed = false;
        if (amountSold <= 0
            || (transition != null && !MatchesTransitionAdmission(transition)))
            return false;
        int nextRemaining = Math.Max(0, RemainingAmount - amountSold);
        completed = nextRemaining <= 0;
        DailyV1ItemDefinition nextItem = completed ? null : ItemDefinition;
        string nextOrigin = completed ? null : OriginCityRuntimeId;
        string nextTarget = completed ? null : TargetCityRuntimeId;
        int nextPlanned = completed ? 0 : PlannedAmount;
        int nextRawRemaining = completed ? 0 : nextRemaining;
        float nextPurchasePrice = completed ? 0f : PurchasePricePerItem;
        int nextWaitDays = 0;
        int nextPendingDays = completed ? 0 : PendingTravelDays;
        string nextDecisionId = completed ? null : OriginDecisionId;
        if (MatchesState(nextItem, nextOrigin, nextTarget, nextPlanned,
                nextRawRemaining, nextPurchasePrice, nextWaitDays,
                nextPendingDays, nextDecisionId))
            return true;
        if (preCommitAdmission != null)
        {
            try { if (!preCommitAdmission()) return false; }
            catch { return false; }
        }
        if (!TryInstallState(nextItem, nextOrigin, nextTarget, nextPlanned,
                nextRawRemaining, nextPurchasePrice, nextWaitDays,
                nextPendingDays, nextDecisionId)) return false;

        if (transition != null && completed
            && !IsExactCoreCompletedNpcSaleTransition(transition))
            throw new InvalidOperationException(
                "Core P12 MerchantDaily completed-sale transition proof was rejected.");

        publishCommitted?.Invoke();
        return true;
    }

    internal bool TryBeginCorePlannedNpcSaleTransition(
        DailyV1NpcRuntimeOwners seller,
        DailyV1NpcRuntimeOwners buyer,
        DailyV1ActionDefinition action,
        DailyV1NpcActionPayloadOwner payload,
        out CompletedPlannedNpcSaleTransition transition)
    {
        transition = null;
        if (seller == null || buyer == null || ReferenceEquals(seller, buyer)
            || action == null || payload == null
            || !ReferenceEquals(seller.MerchantTradePlan, this)
            || !ReferenceEquals(seller.Definitions, Definitions)
            || !ReferenceEquals(buyer.Definitions, Definitions)
            || !ReferenceEquals(seller.ActionSlot?.CurrentAction, action)
            || !ReferenceEquals(seller.ActionSlot?.CurrentPayload, payload)
            || !ReferenceEquals(payload.Action, action)
            || !Definitions.Actions.TryGetValue(action.DefinitionId,
                out DailyV1ActionDefinition admittedAction)
            || !ReferenceEquals(admittedAction, action)
            || action.Values.actionType?.Value
                != DailyV1NpcDefinitionRules.SellGoodsActionTypeValue
            || !IsActive || Revision < 0L || Revision == long.MaxValue
            || seller.Travel == null || seller.Travel.IsTraveling
            || buyer.Travel == null || buyer.Travel.IsTraveling
            || !string.Equals(TargetCityRuntimeId, seller.Travel.CurrentCityRuntimeId,
                StringComparison.Ordinal)
            || !string.Equals(seller.Travel.CurrentCityRuntimeId,
                buyer.Travel.CurrentCityRuntimeId, StringComparison.Ordinal)
            || !ReferenceEquals(payload.TargetItem, ItemDefinition)
            || string.IsNullOrWhiteSpace(payload.OriginDecisionId)
            || !string.Equals(payload.TargetNpcRuntimeId, buyer.RuntimeId,
                StringComparison.Ordinal)
            || payload.TargetCityRuntimeId != null
            || payload.Amount <= 0 || payload.Amount > RemainingAmount
            || payload.TravelReason != NpcTravelReason.None)
            return false;

        transition = new CompletedPlannedNpcSaleTransition(this, seller,
            buyer, action, payload);
        return true;
    }

    internal bool IsExactCoreCompletedNpcSaleTransition(
        CompletedPlannedNpcSaleTransition transition) =>
        transition != null
        && ReferenceEquals(transition.Plan, this)
        && transition.AdmittedRevision >= 0L
        && transition.AdmittedRevision < long.MaxValue
        && transition.ResultRevision == transition.AdmittedRevision + 1L
        && Revision == transition.ResultRevision
        && IsExactCompletedSaleResult(transition)
        && transition.Seller != null
        && ReferenceEquals(transition.Seller.MerchantTradePlan, this)
        && transition.Seller.ActionSlot != null
        && transition.Seller.ActionSlot.Revision == transition.ActionSlotRevision
        && ReferenceEquals(transition.Seller.ActionSlot.CurrentAction,
            transition.Action)
        && ReferenceEquals(transition.Seller.ActionSlot.CurrentPayload,
            transition.Payload)
        && transition.Seller.Travel != null
        && !transition.Seller.Travel.IsTraveling
        && string.Equals(transition.PlanTargetCityRuntimeId,
            transition.Seller.Travel.CurrentCityRuntimeId, StringComparison.Ordinal)
        && transition.Buyer != null
        && transition.Buyer.Travel != null
        && !transition.Buyer.Travel.IsTraveling
        && string.Equals(transition.PlanTargetCityRuntimeId,
            transition.Buyer.Travel.CurrentCityRuntimeId, StringComparison.Ordinal)
        && MatchesTransitionPayload(transition, transition.Payload);

    internal bool IsCurrentCorePlannedNpcSaleTransition(
        CompletedPlannedNpcSaleTransition transition) =>
        MatchesTransitionAdmission(transition);

    private bool MatchesTransitionAdmission(
        CompletedPlannedNpcSaleTransition transition) =>
        transition != null && ReferenceEquals(transition.Plan, this)
        && Revision == transition.AdmittedRevision
        && IsActive
        && ReferenceEquals(ItemDefinition, transition.Item)
        && string.Equals(OriginCityRuntimeId,
            transition.PlanOriginCityRuntimeId, StringComparison.Ordinal)
        && string.Equals(TargetCityRuntimeId,
            transition.PlanTargetCityRuntimeId, StringComparison.Ordinal)
        && PlannedAmount == transition.PlanPlannedAmount
        && RemainingAmount == transition.PlanRemainingAmount
        && PurchasePricePerItem.Equals(transition.PlanPurchasePricePerItem)
        && WaitDaysAtDestination == transition.PlanWaitDaysAtDestination
        && PendingTravelDays == transition.PlanPendingTravelDays
        && string.Equals(OriginDecisionId,
            transition.PlanOriginDecisionId, StringComparison.Ordinal)
        && ReferenceEquals(transition.Seller.MerchantTradePlan, this)
        && transition.Seller.Travel != null && !transition.Seller.Travel.IsTraveling
        && string.Equals(transition.PlanTargetCityRuntimeId,
            transition.Seller.Travel.CurrentCityRuntimeId, StringComparison.Ordinal)
        && transition.Buyer.Travel != null && !transition.Buyer.Travel.IsTraveling
        && string.Equals(transition.PlanTargetCityRuntimeId,
            transition.Buyer.Travel.CurrentCityRuntimeId, StringComparison.Ordinal)
        && ReferenceEquals(transition.Seller.ActionSlot?.CurrentAction,
            transition.Action)
        && ReferenceEquals(transition.Seller.ActionSlot?.CurrentPayload,
            transition.Payload)
        && transition.Seller.ActionSlot.Revision == transition.ActionSlotRevision
        && MatchesTransitionPayload(transition, transition.Payload);

    private bool IsExactCompletedSaleResult(
        CompletedPlannedNpcSaleTransition transition) =>
        transition != null && Revision == transition.ResultRevision
        && !HasData && !IsActive
        && ItemDefinition == null && OriginCityRuntimeId == null
        && TargetCityRuntimeId == null && PlannedAmount == 0
        && RawRemainingAmount == 0 && PurchasePricePerItem == 0f
        && WaitDaysAtDestination == 0 && PendingTravelDays == 0
        && OriginDecisionId == null;

    private static bool MatchesTransitionPayload(
        CompletedPlannedNpcSaleTransition transition,
        DailyV1NpcActionPayloadOwner payload) =>
        transition != null && payload != null
        && ReferenceEquals(transition.Payload, payload)
        && ReferenceEquals(transition.Action, payload.Action)
        && ReferenceEquals(transition.Item, payload.TargetItem)
        && string.Equals(transition.TargetNpcRuntimeId,
            payload.TargetNpcRuntimeId, StringComparison.Ordinal)
        && string.Equals(transition.TargetCityRuntimeId,
            payload.TargetCityRuntimeId, StringComparison.Ordinal)
        && transition.Amount == payload.Amount
        && transition.ExpectedUnitPrice.Equals(payload.ExpectedUnitPrice)
        && transition.SuccessChanceMultiplier.Equals(payload.SuccessChanceMultiplier)
        && transition.TravelReason == payload.TravelReason
        && transition.ExpectedNetValue.Equals(payload.ExpectedNetValue)
        && string.Equals(transition.OriginDecisionId,
            payload.OriginDecisionId, StringComparison.Ordinal)
        && string.Equals(transition.StableOccurrenceKey,
            payload.StableOccurrenceKey, StringComparison.Ordinal)
        && ReferenceEquals(transition.CommercialDecisionEvidence,
            payload.CommercialDecisionEvidence)
        && ReferenceEquals(transition.CommercialScoutingEvidence,
            payload.CommercialScoutingEvidence);
    private void InstallFields(
        DailyV1ItemDefinition itemDefinition,
        string originCityRuntimeId,
        string targetCityRuntimeId,
        int plannedAmount,
        int rawRemainingAmount,
        float purchasePricePerItem,
        int waitDaysAtDestination,
        int pendingTravelDays,
        string originDecisionId,
        long revision)
    {
        ItemDefinition = itemDefinition;
        OriginCityRuntimeId = originCityRuntimeId;
        TargetCityRuntimeId = targetCityRuntimeId;
        PlannedAmount = plannedAmount;
        RawRemainingAmount = rawRemainingAmount;
        PurchasePricePerItem = purchasePricePerItem;
        WaitDaysAtDestination = waitDaysAtDestination;
        PendingTravelDays = pendingTravelDays;
        OriginDecisionId = originDecisionId;
        Revision = revision;
    }

    private static bool IsValidState(
        DailyV1EffectiveDefinitions definitions,
        DailyV1ItemDefinition itemDefinition,
        string originCityRuntimeId,
        string targetCityRuntimeId,
        int plannedAmount,
        int rawRemainingAmount,
        float purchasePricePerItem,
        int waitDaysAtDestination,
        int pendingTravelDays,
        long revision)
    {
        return definitions != null
            && (itemDefinition == null
                || (definitions.Items.TryGetValue(itemDefinition.DefinitionId,
                        out DailyV1ItemDefinition admittedItem)
                    && ReferenceEquals(admittedItem, itemDefinition)))
            && (originCityRuntimeId == null || !string.IsNullOrWhiteSpace(originCityRuntimeId))
            && (targetCityRuntimeId == null || !string.IsNullOrWhiteSpace(targetCityRuntimeId))
            && revision >= 0L
            && plannedAmount >= 0
            && rawRemainingAmount >= 0
            && waitDaysAtDestination >= 0
            && pendingTravelDays >= 0
            && !float.IsNaN(purchasePricePerItem)
            && !float.IsInfinity(purchasePricePerItem)
            && purchasePricePerItem >= 0f
            && (itemDefinition != null || (plannedAmount == 0 && rawRemainingAmount == 0
                && originCityRuntimeId == null && targetCityRuntimeId == null));
    }
}
