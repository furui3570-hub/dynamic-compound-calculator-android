namespace DynamicCompoundCalculator.Android.Services;

public interface IUserInteractionService
{
    Task AlertAsync(string title, string message);
    Task<bool> ConfirmAsync(string title, string message, string accept = "确定", string cancel = "取消");
}

public sealed class UserInteractionService : IUserInteractionService
{
    public Task AlertAsync(string title, string message) =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlertAsync(title, message, "知道了"));

    public Task<bool> ConfirmAsync(string title, string message, string accept = "确定", string cancel = "取消") =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlertAsync(title, message, accept, cancel));
}
