namespace MyAntigravity;

internal sealed partial class MainForm
{
    private readonly SubagentRuns subagents = new();
    private event Action? SubagentsChanged;

    private Task ShowSubagentsAsync()
    {
        using var window = Dialogs.Window("当前会话子代理状态", new Size(715, 435));
        var summary = Caption("");
        var list = new ListBox
        {
            AccessibleName = "子代理调用列表",
            AccessibleDescription = "上下键浏览状态，回车阅读详情。",
            Dock = DockStyle.Fill, IntegralHeight = false, TabIndex = 0
        };
        var details = ReadableText("所选子代理详情");
        details.TabIndex = 1;
        var refresh = new Button { Text = "读取最新状态 (&R)", AutoSize = true };
        var close = new Button { Text = "关闭 (&C)", AutoSize = true, DialogResult = DialogResult.Cancel };
        bool updating = false;

        void ReadSelected()
        {
            var text = list.SelectedItem is SubagentRun item ? item.Details() : "当前会话尚未收到子代理调用。";
            if (details.Text != text)
            {
                details.Text = text;
                details.Select(0, 0);
            }
        }

        void Refresh()
        {
            var selected = (list.SelectedItem as SubagentRun)?.Id;
            var snapshot = subagents.Snapshot();
            updating = true;
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                list.Items.AddRange(snapshot.Cast<object>().ToArray());
                if (snapshot.Length > 0)
                    list.SelectedIndex = Math.Max(0, Array.FindIndex(snapshot, item => item.Id == selected));
            }
            finally
            {
                list.EndUpdate();
                updating = false;
            }
            summary.Text = snapshot.Length == 0 ? "当前会话尚未收到子代理调用。" : $"共 {snapshot.Length} 项子代理调用。";
            if (!details.Focused)
                ReadSelected();
        }

        list.SelectedIndexChanged += (_, _) => { if (!updating) ReadSelected(); };
        list.PreviewKeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) e.IsInputKey = true; };
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || list.SelectedItem is null)
                return;
            e.SuppressKeyPress = true;
            ReadSelected();
            details.Focus();
        };
        refresh.Click += (_, _) => { ReadSelected(); details.Focus(); };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 53));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 47));
        layout.Controls.Add(summary, 0, 0);
        layout.Controls.Add(list, 0, 1);
        layout.Controls.Add(Caption("所选子代理详情"), 0, 2);
        layout.Controls.Add(details, 0, 3);
        Dialogs.Vertical(window, layout, Buttons(1, refresh, close));
        window.CancelButton = close;
        Refresh();
        window.ActiveControl = list.Items.Count > 0 ? list : details;
        SubagentsChanged += Refresh;
        try { window.ShowDialog(this); }
        finally { SubagentsChanged -= Refresh; }
        return Task.CompletedTask;
    }
}
