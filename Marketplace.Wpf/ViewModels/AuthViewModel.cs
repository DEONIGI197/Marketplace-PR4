using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class AuthViewModel : ViewModelBase
{
    private string _login = "";
    private string _password = "";
    private string _confirmPassword = "";
    private bool _isRegisterMode;
    private string? _message;

    public AuthViewModel(INavigator nav, string? message) : base(nav)
    {
        _message = message;
        SubmitCommand = new AsyncCommand(SubmitAsync);
        ToggleModeCommand = new RelayCommand(_ => { IsRegisterMode = !IsRegisterMode; Message = null; });
    }

    public string Login { get => _login; set => Set(ref _login, value); }
    public string Password { get => _password; set => Set(ref _password, value); }
    public string ConfirmPassword { get => _confirmPassword; set => Set(ref _confirmPassword, value); }
    public string? Message { get => _message; set => Set(ref _message, value); }

    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        set
        {
            if (!Set(ref _isRegisterMode, value)) return;
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(SubmitText));
            OnPropertyChanged(nameof(ToggleText));
        }
    }

    public string Title => IsRegisterMode ? "Регистрация" : "Вход";
    public string SubmitText => IsRegisterMode ? "Зарегистрироваться" : "Войти";
    public string ToggleText => IsRegisterMode ? "Уже есть аккаунт? Войти" : "Нет аккаунта? Зарегистрироваться";

    public ICommand SubmitCommand { get; }
    public ICommand ToggleModeCommand { get; }

    private async Task SubmitAsync()
    {
        if (IsRegisterMode && Password != ConfirmPassword)
        {
            Message = "Пароли не совпадают";
            return;
        }

        AuthResponse response = IsRegisterMode
            ? await ApiClient.PostAsync<AuthResponse>("api/auth/register",
                new { login = Login, password = Password, confirmPassword = ConfirmPassword })
            : await ApiClient.PostAsync<AuthResponse>("api/auth/login",
                new { login = Login, password = Password });

        Session.SignIn(response);
        Password = "";
        ConfirmPassword = "";
        Nav.GoCatalog();
    }
}
