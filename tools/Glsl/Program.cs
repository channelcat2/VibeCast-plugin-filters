using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// Makes the shaders of the web from those of Direct3D, so that a video on a website gets exactly the filters of a film: HLSL to SPIR-V with shaderc,
// and from there to GLSL with SPIRV-Cross. Run it after each change of a shader, and commit what it writes. A test fails when that was forgotten.
//
//   Glsl <spirv-cross.exe>
//
// SPIRV-Cross is not in the repository. Build it from https://github.com/KhronosGroup/SPIRV-Cross (its main.cpp and the spirv_*.cpp beside it).
internal static unsafe class Program
{
    private static int Main(string[] args)
    {
        var folder = Path.GetFullPath(Path.Combine(Here(), "..", "..", "src", "shaders"));
        var to = Directory.CreateDirectory(Path.Combine(folder, "web")).FullName;
        var common = File.ReadAllText(Path.Combine(folder, "common.hlsli"));
        var failed = 0;
        foreach (var file in new[] { "crt.hlsl", "looks.hlsl", "modern.hlsl", "anime.hlsl", "nets.hlsl" })
        {
            var text = File.ReadAllText(Path.Combine(folder, file)).Replace("#include \"anime.hlsli\"", File.ReadAllText(Path.Combine(folder, "anime.hlsli"))).Replace("#include \"common.hlsli\"", common);
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(folder, file)), @"^(?:float4|Sheets\d) (\w+)\(V v\)( : SV_Target)?\r?$", RegexOptions.Multiline))
            {
                var name = m.Groups[1].Value;
                try
                {
                    var spv = Path.Combine(Path.GetTempPath(), $"vibecast-{Environment.ProcessId}-{name}.spv");
                    File.WriteAllBytes(spv, Compile(text, name));
                    var glsl = Cross(args[0], spv);
                    File.Delete(spv);
                    File.WriteAllText(Path.Combine(to, name + ".glsl"), glsl);
                    Console.WriteLine($"{name}: {glsl.Length} characters");
                }
                catch (InvalidOperationException e) { failed++; Console.WriteLine($"{name} FAILED: {e.Message}"); }
            }
        }
        if (failed == 0) File.WriteAllText(Path.Combine(to, "from.txt"), Stamp(folder) + "\n");
        return failed;
    }

    /// <summary>What the shaders were made from. The tests work it out in the same way.</summary>
    private static string Stamp(string folder) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Concat(new[] { "common.hlsli", "crt.hlsl", "looks.hlsl", "modern.hlsl", "anime.hlsli", "anime.hlsl", "nets.hlsl" }.Select(f => File.ReadAllText(Path.Combine(folder, f)).Replace("\r", ""))))));

    private static string Here([System.Runtime.CompilerServices.CallerFilePath] string at = "") => Path.GetDirectoryName(at)!;

    private static string Cross(string exe, string spv)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, [spv, "--version", "300", "--es"]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
        var error = p.StandardError.ReadToEndAsync();
        var text = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException(error.Result);
        text = text.Replace("\r\n", "\n");
        // The page finds the textures by these names. One that is read in two ways gets a second one for the same texture.
        text = Regex.Replace(text, @"SPIRV_Cross_Combined(Src|[AB][123]?)(SPIRV_Cross_DummySampler|Smooth)", m => m.Groups[1].Value + (m.Groups[2].Value == "Smooth" ? "_at" : "_of"));
        // The last picture goes onto the page, whose lowest line is the first. Flip is its height then, and 0 for all others.
        text = text.Replace("gl_FragCoord", "vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw)");
        return text.Replace("precision highp int;\n", "precision highp int;\nuniform highp float Flip;\n");
    }

    private static byte[] Compile(string text, string entry)
    {
        var compiler = shaderc_compiler_initialize();
        var options = shaderc_compile_options_initialize();
        shaderc_compile_options_set_source_language(options, 1); // HLSL
        shaderc_compile_options_set_optimization_level(options, 2);
        shaderc_compile_options_set_auto_bind_uniforms(options, true);
        shaderc_compile_options_set_auto_map_locations(options, true);
        shaderc_compile_options_set_generate_debug_info(options); // Keeps the names.
        var bytes = Encoding.UTF8.GetBytes(text);
        var r = shaderc_compile_into_spv(compiler, bytes, (nuint)bytes.Length, 1 /* fragment */, entry, entry, options);
        try
        {
            if (shaderc_result_get_compilation_status(r) != 0) throw new InvalidOperationException(Marshal.PtrToStringUTF8(shaderc_result_get_error_message(r)));
            return new ReadOnlySpan<byte>((void*)shaderc_result_get_bytes(r), (int)shaderc_result_get_length(r)).ToArray();
        }
        finally
        {
            shaderc_result_release(r);
            shaderc_compile_options_release(options);
            shaderc_compiler_release(compiler);
        }
    }

    private const string Dll = "shaderc_shared";
    [DllImport(Dll)] private static extern nint shaderc_compiler_initialize();
    [DllImport(Dll)] private static extern void shaderc_compiler_release(nint compiler);
    [DllImport(Dll)] private static extern nint shaderc_compile_options_initialize();
    [DllImport(Dll)] private static extern void shaderc_compile_options_release(nint options);
    [DllImport(Dll)] private static extern void shaderc_compile_options_set_source_language(nint options, int language);
    [DllImport(Dll)] private static extern void shaderc_compile_options_set_optimization_level(nint options, int level);
    [DllImport(Dll)] private static extern void shaderc_compile_options_set_auto_bind_uniforms(nint options, [MarshalAs(UnmanagedType.I1)] bool on);
    [DllImport(Dll)] private static extern void shaderc_compile_options_set_auto_map_locations(nint options, [MarshalAs(UnmanagedType.I1)] bool on);
    [DllImport(Dll)] private static extern void shaderc_compile_options_set_generate_debug_info(nint options);
    [DllImport(Dll)] private static extern nint shaderc_compile_into_spv(nint compiler, byte[] text, nuint length, int kind, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string entry, nint options);
    [DllImport(Dll)] private static extern int shaderc_result_get_compilation_status(nint result);
    [DllImport(Dll)] private static extern nint shaderc_result_get_error_message(nint result);
    [DllImport(Dll)] private static extern nint shaderc_result_get_bytes(nint result);
    [DllImport(Dll)] private static extern nuint shaderc_result_get_length(nint result);
    [DllImport(Dll)] private static extern void shaderc_result_release(nint result);
}
