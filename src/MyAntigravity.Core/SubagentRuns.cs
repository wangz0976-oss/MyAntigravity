using System.Text.Json;

namespace MyAntigravity;

public sealed record SubagentRun(string Id, string Role, string? Type, string Status)
{
    public string StatusText => Status switch
    {
        "disconnected" => "连接已断开，结果待确认",
        "turn_cancelled" => "本轮已中止，结果待确认",
        _ => AcpDisplayText.ToolStatus(Status)
    };

    internal bool IsActive => Status is "pending" or "in_progress";

    public override string ToString() => $"{AgentText.Visible(Role)} · {StatusText}";

    public string Details() => $"{this}\n类型：{AgentText.Visible(Type ?? "未报告")}\n调用编号：{AgentText.Visible(Id)}";
}

public sealed class SubagentRuns
{
    private readonly Dictionary<string, SubagentRun> runs = new(StringComparer.Ordinal);

    public SubagentRun[] Snapshot() => runs.Values.ToArray();

    public void Clear() => runs.Clear();

    public SubagentRun? Apply(JsonElement update)
    {
        if (update.Text("toolCallId") is not { Length: > 0 } id)
            return null;
        runs.TryGetValue(id, out var previous);
        if (previous is null && update.Text("name") != "invoke_subagent")
            return null;

        var args = update.Field("args");
        var input = update.Field("rawInput");
        var role = args.Text("Role") ?? input.Text("Role");
        var type = args.Text("TypeName") ?? input.Text("TypeName");
        var status = update.Text("status");
        if (status is not ("pending" or "in_progress" or "completed" or "failed" or "cancelled"))
            status = previous?.Status ?? "pending";
        if (previous is { IsActive: false } && (status is "pending" or "in_progress"))
            status = previous.Status;
        var run = new SubagentRun(id, string.IsNullOrWhiteSpace(role) ? previous?.Role ?? "子代理" : role,
            string.IsNullOrWhiteSpace(type) ? previous?.Type : type, status);
        if (previous == run)
            return null;
        runs[id] = run;
        return run;
    }

    internal bool MarkUnconfirmed(string status)
    {
        var active = runs.Values.Where(run => run.IsActive).ToArray();
        foreach (var run in active)
            runs[run.Id] = run with { Status = status };
        return active.Length > 0;
    }
}
