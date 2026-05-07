namespace Eaat.Contracts;

public record DeliveryClaimAttempt(Guid DeliveryId, Guid CourierId);

public record DeliveryClaimResult(Guid DeliveryId, bool Success);