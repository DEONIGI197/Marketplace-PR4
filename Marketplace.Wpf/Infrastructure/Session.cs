using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.Infrastructure;

/// <summary>Текущий пользователь. Гость - это когда никто не вошёл.</summary>
public class Session : ObservableObject
{
    public static Session Instance { get; } = new();

    private string? _login;
    private string? _role;

    public string? Login => _login;
    public bool IsAuthenticated => _login != null;
    public bool IsAdmin => _role == "Admin";

    public void SignIn(AuthResponse response)
    {
        ApiClient.SetToken(response.Token);
        _login = response.Login;
        _role = response.Role;
        NotifyAll();
    }

    public void SignOut()
    {
        ApiClient.SetToken(null);
        _login = null;
        _role = null;
        NotifyAll();
    }

    private void NotifyAll()
    {
        OnPropertyChanged(nameof(Login));
        OnPropertyChanged(nameof(IsAuthenticated));
        OnPropertyChanged(nameof(IsAdmin));
    }
}
