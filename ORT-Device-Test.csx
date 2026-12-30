#r "C:\Users\marce\.nuget\packages\microsoft.ml.onnxruntime.managed\1.32.0\lib\net8.0\Microsoft.ML.OnnxRuntime.dll"

using Microsoft.ML.OnnxRuntime;
using System;
using System.Linq;

Console.WriteLine("=== ORT Device Enumeration Test ===\n");

var env = OrtEnv.Instance();

Console.WriteLine("1) GetAvailableProviders():");
var providers = env.GetAvailableProviders();
foreach (var p in providers)
{
    Console.WriteLine($"   - {p}");
}

Console.WriteLine("\n2) GetHardwareDevices():");
var hardwareDevices = env.GetHardwareDevices();
foreach (var hw in hardwareDevices)
{
    Console.WriteLine($"   - Type: {hw.Type}, Vendor: {hw.Vendor}, VendorId: {hw.VendorId}, DeviceId: {hw.DeviceId}");
    
    if (hw.Metadata != null)
    {
        Console.WriteLine("     Metadata:");
        try
        {
            var entriesProp = hw.Metadata.GetType().GetProperty("Entries");
            if (entriesProp != null)
            {
                var entries = entriesProp.GetValue(hw.Metadata);
                if (entries is System.Collections.IEnumerable enumerable)
                {
                    foreach (var entry in enumerable)
                    {
                        var entryType = entry.GetType();
                        var keyProp = entryType.GetProperty("Key");
                        var valueProp = entryType.GetProperty("Value");
                        if (keyProp != null && valueProp != null)
                        {
                            Console.WriteLine($"       {keyProp.GetValue(entry)} = {valueProp.GetValue(entry)}");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"     [Error reading metadata: {ex.Message}]");
        }
    }
}

Console.WriteLine("\n3) GetEpDevices():");
var epDevices = env.GetEpDevices();
foreach (var ep in epDevices)
{
    Console.WriteLine($"   - EpName: {ep.EpName}, EpVendor: {ep.EpVendor}");
    if (ep.HardwareDevice != null)
    {
        var hw = ep.HardwareDevice;
        Console.WriteLine($"     Hardware: Type={hw.Type}, Vendor={hw.Vendor}, DeviceId={hw.DeviceId}");
    }
    
    if (ep.EpMetadata != null)
    {
        Console.WriteLine("     EP Metadata:");
        try
        {
            var entriesProp = ep.EpMetadata.GetType().GetProperty("Entries");
            if (entriesProp != null)
            {
                var entries = entriesProp.GetValue(ep.EpMetadata);
                if (entries is System.Collections.IEnumerable enumerable)
                {
                    foreach (var entry in enumerable)
                    {
                        var entryType = entry.GetType();
                        var keyProp = entryType.GetProperty("Key");
                        var valueProp = entryType.GetProperty("Value");
                        if (keyProp != null && valueProp != null)
                        {
                            Console.WriteLine($"       {keyProp.GetValue(entry)} = {valueProp.GetValue(entry)}");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"     [Error reading EP metadata: {ex.Message}]");
        }
    }
}

Console.WriteLine("\n=== Test Complete ===");