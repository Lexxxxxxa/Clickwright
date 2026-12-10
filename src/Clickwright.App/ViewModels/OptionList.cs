namespace Clickwright.App.ViewModels;

public static class OptionList
{
    public static void RefreshAll(params IEnumerable<IOption>[] lists)
    {
        foreach (var list in lists)
        {
            foreach (var option in list)
            {
                option.Refresh();
            }
        }
    }
}