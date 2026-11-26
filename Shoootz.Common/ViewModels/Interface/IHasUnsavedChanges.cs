namespace Shoootz.Common.ViewModels.Interface;

public interface IHasUnsavedChanges
{
    bool IsSaveEnabled { get; }
}
