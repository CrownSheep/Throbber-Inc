namespace Throbber.WindowData;

public struct WindowStats
{
    public int Ms { get; }
    public string Url { get; }

    public NetworkStatus NetworkStatus => GetNetworkStatusFromMs(Ms);

    public WindowStats(int ms, string url)
    {
        Ms = ms;
        Url = url;
    }

    private NetworkStatus GetNetworkStatusFromMs(int ms)
    {
        return ms switch
        {
            >= 70 => NetworkStatus.Bad,
            >= 40 => NetworkStatus.Ok,
            _ => NetworkStatus.Good
        };
    }
}