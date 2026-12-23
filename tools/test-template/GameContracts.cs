using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

internal sealed class GameContracts
{
    private static int failures;
    private static int cases;
    private readonly AssemblyDefinition plugin;
    private readonly DefaultAssemblyResolver resolver;
    private readonly string core;
    private readonly List<(MethodDefinition Patch, string Target, string Kind, string Type)> states = new();
    private int patches;
    private int manual;
    private int lookups;

    private GameContracts(AssemblyDefinition plugin, DefaultAssemblyResolver resolver, string core)
    {
        this.plugin = plugin;
        this.resolver = resolver;
        this.core = core;
    }

    public static void Run(string name, Action test)
    {
        cases++;
        Check(name, test);
    }

    private static void Check(string name, Action test)
    {
        try
        {
            var before = failures;
            test();
            if (failures != before) return;
            Console.WriteLine($"  ok   {name}");
        }
        catch (Exception e)
        {
            failures++;
            Console.WriteLine($"  FAIL {name}: {e.Message}");
        }
    }

    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"{what}: expected <{expected}>, got <{actual}>");
        }
    }

    public static void IsTrue(bool condition, string what) => Equal(true, condition, what);
    public static void IsNull(object value, string what) => Equal(null, value, what);

    public static int Finish(int expectedPatches, Action<GameContracts> declarations = null)
    {
        var settings = System.Reflection.Assembly.GetExecutingAssembly()
            .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .Cast<System.Reflection.AssemblyMetadataAttribute>().ToDictionary(a => a.Key, a => a.Value);
        var name = Path.GetFileNameWithoutExtension(settings["Plugin"]);
        Check(name, () =>
        {
            using var resolver = new DefaultAssemblyResolver();
            foreach (var dir in resolver.GetSearchDirectories()) resolver.RemoveSearchDirectory(dir);
            resolver.AddSearchDirectory(settings["Managed"]);
            resolver.AddSearchDirectory(settings["Core"]);
            using var plugin = AssemblyDefinition.ReadAssembly(settings["Plugin"],
                new ReaderParameters { AssemblyResolver = resolver });
            Equal(name, plugin.Name.Name, "plugin assembly");
            var game = new GameContracts(plugin, resolver, settings["Core"]);
            game.Discover();
            declarations?.Invoke(game);
            Console.WriteLine($"  {cases} behaviour cases, {game.patches} attributed patches, " +
                $"{game.manual} manual declarations, {game.lookups} lookups");
            Equal(expectedPatches, game.patches, "attributed patch count");
            var calls = plugin.MainModule.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody)
                .SelectMany(m => m.Body.Instructions).Count(i => i.Operand is MethodReference method
                    && method.DeclaringType.FullName == "HarmonyLib.Harmony" && method.Name == "Patch");
            Equal(calls, game.manual, "Harmony.Patch declarations");
        });
        Console.WriteLine("asset and scene names: not checked");
        return failures == 0 ? 0 : 1;
    }

    private static T Only<T>(IEnumerable<T> candidates, string description)
    {
        var matches = candidates.ToList();
        Equal(1, matches.Count, $"matches for {description}");
        return matches[0];
    }

    private static TypeReference Bind(TypeReference type, TypeReference owner)
    {
        if (owner is not GenericInstanceType closed) return type;
        if (type is GenericParameter parameter && parameter.Type == GenericParameterType.Type)
        {
            return closed.GenericArguments[parameter.Position];
        }
        if (type is GenericInstanceType generic)
        {
            var bound = new GenericInstanceType(generic.ElementType);
            foreach (var argument in generic.GenericArguments) bound.GenericArguments.Add(Bind(argument, owner));
            return bound;
        }
        if (type is ArrayType array) return new ArrayType(Bind(array.ElementType, owner), array.Rank);
        if (type is ByReferenceType byRef) return new ByReferenceType(Bind(byRef.ElementType, owner));
        return type;
    }

    private static IEnumerable<TypeReference> Hierarchy(TypeReference type)
    {
        while (type != null && type.FullName != "System.Object")
        {
            yield return type;
            var parent = type.Resolve().BaseType;
            type = parent == null ? null : Bind(parent, type);
        }
    }

    private static TypeReference FindField(TypeReference type, string name, bool nonPublic = false)
    {
        foreach (var owner in Hierarchy(type))
        {
            var field = owner.Resolve().Fields.SingleOrDefault(f => f.Name == name);
            if (field == null) continue;
            IsTrue(!field.IsStatic, $"instance field {field.FullName}");
            if (nonPublic)
            {
                IsTrue(!field.IsPublic && (owner == type || !field.IsPrivate), $"nonpublic field {field.FullName}");
            }
            return Bind(field.FieldType, owner);
        }
        throw new MissingFieldException(type.FullName, name);
    }

    private TypeDefinition LookupType(string name)
    {
        var assembly = name.StartsWith("BepInEx.") ? "BepInEx"
            : name.StartsWith("Chicken.UI.") ? "littlechickengamecompany.chicken-ui.runtime"
            : name.StartsWith("Chicken.Utilities.") ? "littlechickengamecompany.chicken-utilities.runtime" : "Vampire.Runtime";
        var module = resolver.Resolve(new AssemblyNameReference(assembly, null)).MainModule;
        return module.GetType(name) ?? throw new TypeLoadException($"{assembly}: missing {name}");
    }

    public void Field(string type, string name, string expected, bool nonPublic = false)
    {
        lookups++;
        Check($"{type}.{name}", () => Equal(expected, FindField(LookupType(type), name, nonPublic).FullName, "field type"));
    }

    public void Property(string type, string name, string expected, bool writable = false, bool isStatic = false)
    {
        lookups++;
        Check($"{type}.{name}", () =>
        {
            var owner = LookupType(type);
            var property = Only(owner.Properties.Where(p => p.Name == name && !p.HasParameters), name);
            var accessor = writable ? property.SetMethod : property.GetMethod;
            IsTrue(accessor != null, writable ? "setter" : "getter");
            Equal(isStatic, accessor.IsStatic, "static accessor");
            if (type.StartsWith("BepInEx.")) IsTrue(accessor.IsPublic, "public getter");
            Equal(expected, property.PropertyType.FullName, "property type");
        });
    }

    public void Postfix(string type, string method, string patchType, string postfix, bool optional = false)
    {
        manual++;
        Check($"{patchType}.{postfix} -> {type}.{method}", () =>
        {
            var patch = Only(plugin.MainModule.GetTypes().Where(t => t.Name == patchType)
                .SelectMany(t => t.Methods).Where(m => m.Name == postfix), postfix);
            if (!optional)
            {
                Validate(patch, "Postfix", LookupType(type), method, Array.Empty<string>());
                return;
            }

            var plugins = Path.GetFullPath(Path.Combine(core, "..", "plugins"));
            var files = Directory.Exists(plugins)
                ? Directory.EnumerateFiles(plugins, "*.dll", SearchOption.AllDirectories)
                : Enumerable.Empty<string>();
            foreach (var file in files)
            {
                AssemblyDefinition candidate;
                try
                {
                    candidate = AssemblyDefinition.ReadAssembly(file, new ReaderParameters { AssemblyResolver = resolver });
                }
                catch (BadImageFormatException)
                {
                    continue; // Native plugin
                }
                using (candidate)
                {
                    var owner = candidate.MainModule.GetTypes().SingleOrDefault(t => t.Name == type);
                    if (owner == null) continue;
                    Validate(patch, "Postfix", owner, method, null);
                    return;
                }
            }
            Console.WriteLine($"  optional {type} absent, target skipped");
        });
    }

    private static IEnumerable<CustomAttribute> Harmony(ICustomAttributeProvider member) =>
        member.CustomAttributes.Where(a => a.AttributeType.Namespace == "HarmonyLib");

    private void Discover()
    {
        foreach (var type in plugin.MainModule.GetTypes())
        {
            var attributes = Harmony(type).ToArray();
            var count = patches;
            foreach (var method in type.Methods)
            {
                var local = Harmony(method).ToArray();
                if (attributes.Length > 0 && method.Name is "TargetMethod" or "TargetMethods" or "Transpiler")
                {
                    throw new NotSupportedException($"Unsupported Harmony convention {type.Name}.{method.Name}");
                }
                var conventional = attributes.Length > 0 && method.Name is "Prefix" or "Postfix" or "Finalizer";
                if (!conventional && local.Length == 0) continue;
                patches++;
                Check($"{type.Name}.{method.Name}", () =>
                {
                    var roles = local.Where(a => a.AttributeType.Name != "HarmonyPatch")
                        .Select(a => a.AttributeType.Name).ToList();
                    if (conventional && roles.Count == 0) roles.Add("Harmony" + method.Name);
                    var role = Only(roles, "patch role");
                    if (conventional) Equal("Harmony" + method.Name, role, "patch convention");
                    IsTrue(role is "HarmonyPrefix" or "HarmonyPostfix" or "HarmonyFinalizer", $"supported role {role}");
                    ReadTarget(method, role.Substring("Harmony".Length), attributes,
                        local.Where(a => a.AttributeType.Name == "HarmonyPatch"));
                });
            }
            if (attributes.Length > 0 && patches == count)
            {
                throw new InvalidOperationException($"{type.FullName}: unsupported patch class or no patch methods");
            }
        }

        foreach (var state in states)
        {
            Check($"{state.Target} __state", () =>
            {
                var partner = Only(states.Where(s => s.Patch.DeclaringType == state.Patch.DeclaringType
                    && s.Target == state.Target && (s.Kind == "Prefix") != (state.Kind == "Prefix")), "paired __state");
                Equal(state.Type, partner.Type, "state type");
            });
        }
    }

    private void ReadTarget(MethodDefinition patch, string kind, CustomAttribute[] defaults,
        IEnumerable<CustomAttribute> overrides)
    {
        TypeReference type = null;
        string name = null;
        string[] signature = null;
        var getter = false;
        // A method can replace individual parts of the class target (e.g. wardrobe tabs).
        foreach (var layer in new[] { defaults.AsEnumerable(), overrides })
        {
            var seen = new HashSet<string>();
            foreach (var attribute in layer)
            {
                Equal("HarmonyPatch", attribute.AttributeType.Name, "supported target annotation");
                IsTrue(!attribute.HasFields && !attribute.HasProperties, "supported patch arguments");
                foreach (var arg in attribute.ConstructorArguments)
                {
                    IsTrue(seen.Add(arg.Type.FullName), $"duplicate patch argument {arg.Type}");
                    switch (arg.Type.FullName)
                    {
                        case "System.Type":
                            type = (TypeReference)arg.Value;
                            break;
                        case "System.String":
                            name = (string)arg.Value;
                            break;
                        case "HarmonyLib.MethodType":
                            Equal(1, (int)arg.Value, "MethodType.Getter");
                            getter = true;
                            break;
                        case "System.Type[]":
                            signature = ((CustomAttributeArgument[])arg.Value)
                                .Select(a => ((TypeReference)a.Value).FullName).ToArray();
                            break;
                        default:
                            throw new NotSupportedException($"Unsupported patch argument {arg.Type}: {arg.Value}");
                    }
                }
            }
        }
        IsTrue(type != null && !string.IsNullOrEmpty(name), "complete patch target");
        Validate(patch, kind, type, getter ? "get_" + name : name, signature);
    }

    private void Validate(MethodDefinition patch, string kind, TypeReference type, string name, string[] signature)
    {
        var label = $"{type.FullName}.{name}" + (signature == null ? "" : $"({string.Join(", ", signature)})");
        var candidates = type.Resolve().Methods.Where(m => m.Name == name);
        if (signature != null)
        {
            candidates = candidates.Where(m => m.Parameters.Select(p => Bind(p.ParameterType, type).FullName)
                .SequenceEqual(signature));
        }
        var target = Only(candidates, label);
        IsTrue(!target.HasGenericParameters && !type.ContainsGenericParameter, $"closed target {label}");
        IsTrue(patch.IsStatic && !patch.HasGenericParameters, "static patch");
        IsTrue(patch.ReturnType.FullName == "System.Void"
            || (kind == "Prefix" && patch.ReturnType.FullName == "System.Boolean")
            || (kind == "Finalizer" && patch.ReturnType.FullName == "System.Exception"), "supported patch return");

        foreach (var parameter in patch.Parameters)
        {
            var key = parameter.Name;
            var context = $"{label} injection {key}";
            var actual = Unwrap(parameter.ParameterType);
            IsTrue(!Harmony(parameter).Any(), $"{context} unsupported annotation");
            TypeReference expected;
            switch (key)
            {
                case "__state":
                    if (kind == "Prefix") IsTrue(parameter.ParameterType.IsByReference, context + " ref/out");
                    states.Add((patch, target.FullName, kind, actual.FullName));
                    continue;
                case "__exception":
                    Equal("Finalizer", kind, context);
                    Equal("System.Exception", actual.FullName, context);
                    continue;
                case "__instance":
                    IsTrue(!target.IsStatic, context);
                    expected = type;
                    break;
                case "__result":
                    expected = Bind(target.ReturnType, type);
                    IsTrue(expected.FullName != "System.Void", context);
                    break;
                default:
                    if (key.StartsWith("___"))
                    {
                        expected = FindField(type, key.Substring(3));
                    }
                    else
                    {
                        ParameterDefinition original;
                        if (key.StartsWith("__"))
                        {
                            IsTrue(int.TryParse(key.Substring(2), out var index) && index >= 0
                                && index < target.Parameters.Count, context);
                            original = target.Parameters[index];
                        }
                        else
                        {
                            original = Only(target.Parameters.Where(p => p.Name == key), context);
                        }
                        expected = Bind(original.ParameterType, type);
                    }
                    break;
            }
            Equal(Unwrap(expected).FullName, actual.FullName, context);
        }
    }

    private static TypeReference Unwrap(TypeReference type) => type is ByReferenceType reference
        ? reference.ElementType : type;
}
