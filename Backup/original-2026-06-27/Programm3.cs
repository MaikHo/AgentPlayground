using System.ClientModel;
using System.ClientModel.Primitives;
using System.ComponentModel;
using System.Net;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;


const string Endpoint = "http://localhost:1234/v1";
const string Model = "qwen/qwen3-4b-2507";
const string ApiKey = "lm-studio";

var httpClient = new HttpClient(new HttpClientHandler
{
    Proxy = new WebProxy("http://localhost:8080"),
    UseProxy = true,
});

var openAiClient = new OpenAIClient(
    new ApiKeyCredential(ApiKey),
    new OpenAIClientOptions
    {
        Endpoint = new Uri(Endpoint),
        Transport = new HttpClientPipelineTransport(httpClient)
    });

var jokeAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "JokeBuddy",
    instructions: "Du bist Joke Buddy und liebst Chuck Norris Witze.",
    tools: [AIFunctionFactory.Create(GetCurrentTime)] // Function Call
    );

var agentSession = await jokeAgent.CreateSessionAsync();

while (true)
{
    Console.Write("Du: ");
    var input = Console.ReadLine();
    if(input=="exit") break;

    var response = await jokeAgent.RunAsync(input, agentSession);
    Console.WriteLine($"JokeBuddy: {response.Text}");
}

// Function Call
[Description("Gibt die aktuelle Uhrzeit und das aktuelle Datum zurück")]
static string GetCurrentTime()
{
    Console.WriteLine("[TOOL] GetCurrentTime wurde aufgerufen");

    return DateTime.Now.ToString("f");
}