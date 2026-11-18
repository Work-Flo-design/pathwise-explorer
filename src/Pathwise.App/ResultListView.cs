using System.Collections;
using System.Windows.Controls;

namespace Pathwise.App;

public sealed class ResultListView : ListView
{
    internal void RestoreSelection(IEnumerable entries) => SetSelectedItems(entries);
}
