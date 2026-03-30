using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using NetworkAnalyzer.Models;
using NetworkAnalyzer.Services;

namespace NetworkAnalyzer.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private const int MaxHistorySize = 50;

    private NetworkInterfaceInfo? _selectedInterface;
    private string _urlInput = string.Empty;
    private UrlInfo? _currentUrlInfo;
    private string _pingResult = string.Empty;
    private string _dnsResult = string.Empty;
    private bool _isBusy;

    public MainViewModel()
    {
        RefreshInterfacesCommand = new RelayCommand(_ => LoadInterfaces());
        AnalyzeUrlCommand = new RelayCommand(_ => AnalyzeUrl(), _ => !string.IsNullOrWhiteSpace(UrlInput));
        PingCommand = new RelayCommand(_ => _ = DoPingAsync(), _ => CurrentUrlInfo != null && !IsBusy);
        DnsCommand = new RelayCommand(_ => _ = DoDnsAsync(), _ => CurrentUrlInfo != null && !IsBusy);

        LoadInterfaces();
    }

    public ObservableCollection<NetworkInterfaceInfo> Interfaces { get; } = new();
    public ObservableCollection<UrlInfo> UrlHistory { get; } = new();

    public NetworkInterfaceInfo? SelectedInterface
    {
        get => _selectedInterface;
        set { _selectedInterface = value; OnPropertyChanged(); }
    }

    public string UrlInput
    {
        get => _urlInput;
        set { _urlInput = value; OnPropertyChanged(); }
    }

    public UrlInfo? CurrentUrlInfo
    {
        get => _currentUrlInfo;
        set { _currentUrlInfo = value; OnPropertyChanged(); }
    }

    public string PingResult
    {
        get => _pingResult;
        set { _pingResult = value; OnPropertyChanged(); }
    }

    public string DnsResult
    {
        get => _dnsResult;
        set { _dnsResult = value; OnPropertyChanged(); }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); }
    }

    public ICommand RefreshInterfacesCommand { get; }
    public ICommand AnalyzeUrlCommand { get; }
    public ICommand PingCommand { get; }
    public ICommand DnsCommand { get; }

    private void LoadInterfaces()
    {
        try
        {
            Interfaces.Clear();
            foreach (var ni in NetworkService.GetNetworkInterfaces())
                Interfaces.Add(ni);

            if (Interfaces.Count > 0)
                SelectedInterface = Interfaces[0];
        }
        catch (Exception ex)
        {
            PingResult = $"Не удалось загрузить интерфейсы: {ex.Message}";
        }
    }

    private void AnalyzeUrl()
    {
        try
        {
            var info = NetworkService.ParseUrl(UrlInput);
            CurrentUrlInfo = info;
            UrlHistory.Insert(0, info);
            while (UrlHistory.Count > MaxHistorySize)
                UrlHistory.RemoveAt(UrlHistory.Count - 1);
            PingResult = string.Empty;
            DnsResult = string.Empty;
        }
        catch (Exception ex)
        {
            CurrentUrlInfo = null;
            PingResult = $"Ошибка парсинга URL: {ex.Message}";
        }
    }

    private async Task DoPingAsync()
    {
        if (CurrentUrlInfo == null) return;
        IsBusy = true;
        try
        {
            PingResult = "Выполняется ping...";
            PingResult = await NetworkService.PingHost(CurrentUrlInfo.Host);
        }
        catch (Exception ex)
        {
            PingResult = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DoDnsAsync()
    {
        if (CurrentUrlInfo == null) return;
        IsBusy = true;
        try
        {
            DnsResult = "Запрос DNS...";
            DnsResult = await NetworkService.GetDnsInfo(CurrentUrlInfo.Host);
        }
        catch (Exception ex)
        {
            DnsResult = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
