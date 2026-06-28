//var builder = WebApplication.CreateBuilder(args);
//var app = builder.Build();

//app.MapGet("/", () => "Hello World!");

//app.Run();


//var chatClient = openAiClient.GetChatClient(Model).AsIChatClient();

//var response = await chatClient.GetResponseAsync("Kannst du Deutsch?");
//Console.WriteLine(response.Text);

using Microsoft.Extensions.AI;
using System.ClientModel;
using OpenAI;

const string Endpoint = "http://localhost:1234/v1";
const string Model = "qwen/qwen3.5-9b";
const string ApiKey = "lm-studio";

var openAiClient = new OpenAIClient(
    new ApiKeyCredential(ApiKey),
    new OpenAIClientOptions
    {
        Endpoint = new Uri(Endpoint)
    });

var jokeAgent = openAiClient.GetChatClient(Model).AsIChatClient().AsAIAgent(
//var jokeAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "JokeBuddy",
    instructions: "Du bist Joke Buddy und liebst Chuck Norris Witze."
    );

while (true)
{
    Console.Write("Du: ");
    var input = Console.ReadLine();
    if(input=="exit") break;

    var response = await jokeAgent.RunAsync(input);
    Console.WriteLine($"JokeBuddy: {response.Text}");
}