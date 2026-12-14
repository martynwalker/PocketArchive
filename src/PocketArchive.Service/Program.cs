using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PocketArchive.Service;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "PocketArchive");
builder.Services.AddHostedService<Worker>();

await builder.Build().RunAsync();
