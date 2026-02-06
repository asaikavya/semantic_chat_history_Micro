using HandlebarsDotNet;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Microsoft.SemanticKernel.PromptTemplates.Handlebars;
using System.Net.Http;

// 1. SETUP
var modelId = "phi3";
var apiKey = "ignore";
var client = new HttpClient { BaseAddress = new Uri("http://localhost:11434/v1/") };

client.Timeout = TimeSpan.FromMinutes(10);

var builder = Kernel.CreateBuilder();
builder.AddOpenAIChatCompletion(modelId, apiKey, httpClient: client);
var kernel = builder.Build();

var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();

// 2. INITIALIZE HISTORY
var ChatHistory = new ChatHistory();

ChatHistory.AddSystemMessage("You are a helpful AI assistant.");

// 3. FIRST INTERACTION
Console.WriteLine("--- Starting Chat ---");



// --- TEST 1: Standard Prompt Template ---
Console.WriteLine("\n[1] Running Career Advisor Prompt...");

var skTemplateFactory = new KernelPromptTemplateFactory();
var skPromptTemplate = skTemplateFactory.Create(new PromptTemplateConfig(
    """
    You are a helpful career advisor. Based on the users's skills and interest, suggest up to 5 suitable roles.
    Return the output as JSON.
    My skills are: {{$skills}}. My interests are: {{$interests}}.
    """
));

var skRenderedPrompt = await skPromptTemplate.RenderAsync(kernel, new KernelArguments
{
    ["skills"] = "Software Engineering, C#, Python, Drawing, Guitar, Dance",
    ["interests"] = "Education, Psychology, Programming, Helping Others"
});

ChatHistory.AddUserMessage(skRenderedPrompt);
await GetReply(); 


// --- TEST 2: Handlebars Template ---
Console.WriteLine("\n[2] Running Handlebars Skill Gap Prompt...");

var hbTemplateFactory = new HandlebarsPromptTemplateFactory();
var hbPromptTemplate = hbTemplateFactory.Create(new PromptTemplateConfig()
{
    TemplateFormat = "handlebars",
    Name = "MissingSkillsPrompt",
    Template = """
            <message role="system">Instructions: Analyze the skill gap.</message>
            <message role="user">Target Role: {{targetRole}}</message>
            <message role="user">Current Skills: {{currentSkills}}</message>
         """
});

var hbRenderedPrompt = await hbPromptTemplate.RenderAsync(kernel, new KernelArguments
{
    ["targetRole"] = "Game Developer",
    ["currentSkills"] = "Software Engineering, C#, Python, Drawing, Guitar, Dance"
});


ChatHistory.AddUserMessage(hbRenderedPrompt);
await GetReply();


// --- TEST 3: Manual Chat ---
Console.WriteLine("\n[3] Manual Chat Mode");
Console.WriteLine("Assistant: How can I help you?");
Console.Write("User: ");
string input = Console.ReadLine()!;

if (!string.IsNullOrWhiteSpace(input))
{
    ChatHistory.AddUserMessage(input);
    await GetReply();
}


async Task GetReply()
{
    Console.Write("Phi-3 Thinking... ");

    var result = await chatCompletionService.GetChatMessageContentAsync(ChatHistory);

    Console.WriteLine("\nPhi-3: " + result.Content);
    ChatHistory.AddAssistantMessage(result.Content);
}