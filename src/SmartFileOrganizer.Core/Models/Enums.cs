namespace SmartFileOrganizer.Core.Models;

public enum OrganizeMode
{
    Move = 0,
    Copy = 1,
}

public enum PlanItemStatus
{
    Planned = 0,
    DuplicateRenamed = 1,
    Skipped = 2,
    Error = 3,
}

public enum ItemResultStatus
{
    Completed = 0,
    Skipped = 1,
    Error = 2,
}

public enum RunStatus
{
    Completed = 0,
    Canceled = 1,
    Failed = 2,
}

public enum LogLevel
{
    Debug = 0,
    Info = 1,
    Warn = 2,
    Error = 3,
}


