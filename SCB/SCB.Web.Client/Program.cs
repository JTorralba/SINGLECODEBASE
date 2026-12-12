using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SCB.Shared.Services;
using SCB.Web.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddSingleton<IFormFactor, FormFactor>();

await builder.Build().RunAsync();
