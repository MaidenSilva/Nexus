using System.Threading.Tasks;

namespace Nexus.Desktop;

/// <summary>Telas que recarregam seus dados ao serem exibidas.</summary>
public interface IRefreshableView
{
    Task RefreshAsync();
}
