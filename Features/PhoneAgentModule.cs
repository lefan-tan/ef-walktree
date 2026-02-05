using ef_walk_tree.Data;
using ef_walk_tree.Models;
using Spectre.Console;
using Task = System.Threading.Tasks.Task;

namespace ef_walk_tree.Features;

public class PhoneAgentModule : IPreDeleteHandler<PhoneAgent>
{
    public async Task HandleAsync(
        Guid teamId,
        IEnumerable<PhoneAgent> entities,
        CancellationToken ct
    )
    {
        AnsiConsole.MarkupLine($"  [blue]Cleaning up PhoneAgent resources for Team {teamId}[/]");
        foreach (var agent in entities)
        {
            AnsiConsole.MarkupLine(
                $"    [grey]- Deleting external config for PhoneAgent {agent.Id}[/]"
            );
            // Simulate external API cleanup (e.g., delete telephony provider config)
            await Task.Delay(100, ct);
        }
    }
}
