namespace Leauge_Auto_Accept
{
    /// <summary>Implemented by views that need to rebuild their content (e.g. when League connects).</summary>
    internal interface IRefreshableView
    {
        void RefreshUi();
    }
}
