using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using OpenAI;
using OpenAI.Chat;

const string Endpoint = "http://localhost:1234/v1";
//const string Model = "qwen/qwen3-4b-2507";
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