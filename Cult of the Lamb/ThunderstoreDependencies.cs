using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

// Compiled by Windows PowerShell during packaging. Only Cecil reads staged DLLs.
public static class ThunderstoreDependencies
{
    // Use exact Thunderstore release IDs. Verify BepInPlugin in the published DLL
    // before adding a release, even when the package and plugin versions look alike.
    private static readonly Dictionary<string, string[]> Providers = new Dictionary<string, string[]>
    {
        { "xhayper-COTL_API-0.2.5", new[] { "io.github.xhayper.COTL_API", "0.2.5" } },
        { "xhayper-COTL_API-0.3.1", new[] { "io.github.xhayper.COTL_API", "0.3.1" } },
        { "p1xel8ted-BepInEx_Configuration_Manager-18.4.1", new[] { "com.bepis.bepinex.configurationmanager", "18.4.1" } }
    };

    public static void Check(string stage, string primary, string[] packages, string libraries)
    {
        var available = new Dictionary<string, Version>(StringComparer.Ordinal);
        var required = new Dictionary<string, Version>(StringComparer.Ordinal);
        foreach (string package in packages)
        {
            string[] provider;
            if (Providers.TryGetValue(package, out provider))
            {
                available.Add(provider[0], new Version(provider[1]));
                Console.WriteLine("{0} provides {1} {2}", package, provider[0], provider[1]);
            }
            else if (package != "BepInEx-BepInExPack_CultOfTheLamb-5.4.2101")
            {
                Console.WriteLine("warning : Unmapped package {0}. Verify its plugins before relying on it.", package);
            }
        }

        bool foundPrimary = false;
        using (var resolver = new DefaultAssemblyResolver())
        {
            // Cecil needs the loader to decode the DependencyFlags enum.
            resolver.AddSearchDirectory(libraries);
            var options = new ReaderParameters { AssemblyResolver = resolver };
            foreach (string file in Directory.GetFiles(Path.Combine(stage, "plugins"), "*.dll", SearchOption.AllDirectories))
            {
                using (var module = ModuleDefinition.ReadModule(file, options))
                {
                    foreach (var type in module.GetTypes())
                    {
                        var plugin = type.CustomAttributes.SingleOrDefault(a => a.AttributeType.FullName == "BepInEx.BepInPlugin");
                        if (plugin == null || type.IsAbstract)
                        {
                            continue;
                        }
                        foundPrimary |= String.Equals(file, primary, StringComparison.OrdinalIgnoreCase);
                        string guid = (string)plugin.ConstructorArguments[0].Value;
                        var version = new Version((string)plugin.ConstructorArguments[2].Value);
                        Console.WriteLine("Staged {0} {1}", guid, version);
                        available.Add(guid, version);

                        foreach (var attribute in type.CustomAttributes.Where(a => a.AttributeType.FullName == "BepInEx.BepInDependency"))
                        {
                            string id = (string)attribute.ConstructorArguments[0].Value;
                            object value = attribute.ConstructorArguments[1].Value;
                            if (value is int && (int)value == 2) // BepInEx 5 SoftDependency
                            {
                                Console.WriteLine("Optional {0}", id);
                                continue;
                            }
                            var minimum = value is string ? new Version((string)value) : new Version(0, 0);
                            Version previous;
                            if (!required.TryGetValue(id, out previous) || minimum > previous)
                            {
                                required[id] = minimum;
                            }
                        }
                    }
                }
            }
        }
        if (!foundPrimary)
        {
            throw new InvalidDataException("No BepInPlugin found in " + primary);
        }
        foreach (var dependency in required)
        {
            Version actual;
            if (!available.TryGetValue(dependency.Key, out actual) || actual < dependency.Value)
            {
                throw new InvalidDataException(String.Format("Requires {0} >= {1}, found {2}. Check bundled plugins and exact package mappings.",
                    dependency.Key, dependency.Value, actual == null ? "no verified provider" : actual.ToString()));
            }
            Console.WriteLine("Verified {0} >= {1} with {2}", dependency.Key, dependency.Value, actual);
        }
    }
}
