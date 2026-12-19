namespace TaskManagement.Shared.Models;

public static class WorkItemValues
{
    public const string Pending = "Pending";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";

    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";

    public const string StatusError = "Status must be " + Pending + ", " + InProgress + ", or " + Completed + ".";
    public const string PriorityError = "Priority must be " + Low + ", " + Medium + ", or " + High + ".";
}
