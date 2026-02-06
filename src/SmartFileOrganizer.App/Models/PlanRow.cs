using SmartFileOrganizer.App.Mvvm;
using SmartFileOrganizer.Core.Models;

namespace SmartFileOrganizer.App.Models;

public sealed class PlanRow : ObservableObject
{
    public PlanRow(OrganizePlanItem plan)
    {
        PlanItem = plan ?? throw new ArgumentNullException(nameof(plan));
        _status = plan.Status.ToString();
        _message = plan.Message ?? string.Empty;
    }

    public OrganizePlanItem PlanItem { get; }

    public string SourcePath => PlanItem.SourcePath;
    public string Extension => PlanItem.Extension;
    public string Category => PlanItem.Category;
    public string DestinationPath => PlanItem.DestinationPath;

    private string _status;
    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private string _message;
    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }
}


