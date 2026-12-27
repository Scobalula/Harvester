namespace Harvester.Desktop.ViewModels;

internal sealed class PartialProgress(IProgress<int> total, int index, int count) : IProgress<int>
{
    public void Report(int value)
    {
        total.Report(((index * 100) + value) / count);
    }
}
