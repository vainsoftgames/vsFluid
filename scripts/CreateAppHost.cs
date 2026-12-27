using Microsoft.NET.HostModel.AppHost;
HostWriter.CreateAppHost(args[0], args[1], args[2], windowsGraphicalUserInterface: args[3] == "gui", assemblyToCopyResourcesFrom: args.Length > 4 ? args[4] : null);

