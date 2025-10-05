// Program.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using OpenAI;

namespace AgentAsMcpTool
{
    internal class Program
    {
        private static async Task Main()
        {
            Console.WriteLine("🚀 Starting MCP server...");

            // 1) Create the agent to expose via MCP
            AIAgent agent = new AzureOpenAIClient(
                    new Uri("https://myaiserviceluiscoco.openai.azure.com"),
                    new AzureCliCredential())
                .GetChatClient("gpt-4o-mini")
                .CreateAIAgent(
                    instructions: "You are good at telling jokes.",
                    name: "Joker"
                );

            // 2) Convert the agent into an MCP tool
            McpServerTool tool = McpServerTool.Create(agent.AsAIFunction());

            // 3) Build and run the MCP host
            HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(settings: null);
            builder.Services
                .AddLogging(x => x.AddConsole().SetMinimumLevel(LogLevel.Information))
                .AddMcpServer()
                .WithStdioServerTransport()
                .WithTools([tool]);

            // Optional: Add a hosted service to print liveness confirmation
            builder.Services.AddHostedService<StartupNotifier>();

            var host = builder.Build();

            Console.WriteLine("✅ MCP Server initialized. Listening via STDIO...");
            Console.WriteLine("👉 Try connecting with an MCP-compatible client (like the VSCode MCP extension).");

            await host.RunAsync();
        }
    }

    // 4) A simple background task to confirm startup
    public class StartupNotifier : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine($"[{DateTime.Now:T}] MCP Server is running. Waiting for client requests...");
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine($"[{DateTime.Now:T}] MCP Server stopped.");
            return Task.CompletedTask;
        }
    }
}
