namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Collects the warnings reported through <see cref="ProviderWarnings.Add"/> while it is open.
/// Scopes can be nested. A warning goes to the innermost open scope only.
/// </summary>
public sealed class ProviderWarningScope : IDisposable
{
    private static readonly AsyncLocal<ProviderWarningScope?> Current = new AsyncLocal<ProviderWarningScope?>();

    private readonly object _lock = new object();
    private readonly List<ProviderWarning> _warnings = new List<ProviderWarning>();
    private readonly ProviderWarningScope? _parent;

    private ProviderWarningScope(ProviderWarningScope? parent)
    {
        _parent = parent;
    }

    /// <summary>
    /// Gets the warnings reported so far, in the order they were reported.
    /// </summary>
    public IReadOnlyList<ProviderWarning> Warnings
    {
        get
        {
            lock (_lock)
            {
                return _warnings.ToArray();
            }
        }
    }

    internal static ProviderWarningScope Begin()
    {
        ProviderWarningScope scope = new ProviderWarningScope(Current.Value);
        Current.Value = scope;
        return scope;
    }

    internal static void Report(ProviderWarning warning)
    {
        ProviderWarningScope? scope = Current.Value;
        if (scope is null)
        {
            return;
        }

        lock (scope._lock)
        {
            scope._warnings.Add(warning);
        }
    }

    /// <summary>
    /// Stops collecting. Warnings reported afterwards go to the scope that was open before this one, if any.
    /// </summary>
    public void Dispose()
    {
        Current.Value = _parent;
    }
}
