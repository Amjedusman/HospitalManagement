using System.Text.Json;
using System.Text.Json.Serialization;
using HospitalManagement.Application;
using HospitalManagement.Application.Features.Scheduling;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.Common;
using HospitalManagement.Infrastructure;

namespace HospitalManagement.API.Scheduling;

internal static class SchedulingImport
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length != 3 || args[0] != "scheduling" || args[1] != "import")
        {
            Console.Error.WriteLine("Usage: dotnet HospitalManagement.API.dll scheduling import <file>");
            return 2;
        }

        var file = args[2];
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        Console.CancelKeyPress += cancel;
        try
        {
            var serializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
                RespectNullableAnnotations = true,
                RespectRequiredConstructorParameters = true
            };
            serializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

            await using var source = File.OpenRead(file);
            var input = await JsonSerializer.DeserializeAsync<SchedulingProvisioningInput>(
                source, serializerOptions, cancellation.Token);
            if (input is null)
            {
                throw new SchedulingProvisioningException("The import file must contain one scheduling batch.");
            }

            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [] });
            builder.Logging.ClearProviders();
            builder.Services.AddSchedulingProvisioning();
            builder.Services.AddInfrastructure(builder.Configuration);
            using var host = builder.Build();
            await using var scope = host.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISchedulingProvisioningService>()
                .ImportAsync(input, cancellation.Token);

            Console.WriteLine("Scheduling import committed.");
            return 0;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Console.Error.WriteLine("Scheduling import interrupted. Check persisted state before retrying if the interruption occurred during commit.");
            return 1;
        }
        catch (Exception exception) when (exception is JsonException or SchedulingProvisioningException or DomainException)
        {
            Console.Error.WriteLine(exception.Message);
            return 2;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine("The scheduling import could not read the specified file.");
            return 2;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Scheduling import failed ({exception.GetType().Name}). Verify configuration, migration status, and persisted state.");
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= cancel;
        }
    }
}
