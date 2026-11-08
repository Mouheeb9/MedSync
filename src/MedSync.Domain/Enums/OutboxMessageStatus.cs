namespace MedSync.Domain.Enums;

public enum OutboxMessageStatus
{
    Pending,
    Published,
    Failed,
    Abandoned
}
