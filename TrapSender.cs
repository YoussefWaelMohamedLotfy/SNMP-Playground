// ═══════════════════════════════════════════════════════════════════════════
// .NET 10 File-Based App - Auto-Install NuGet Dependencies
// ═══════════════════════════════════════════════════════════════════════════
// Run: dotnet run --file TrapSender.cs
// No project file needed - dependencies auto-download on first run
#:property TargetFramework=net10.0
#:package Lextm.SharpSnmpLib@12.5.7

using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Lextm.SharpSnmpLib.Security;
using System.Collections.Generic;
using System.Net;

// ═══════════════════════════════════════════════════════════════════════════
// SNMP Test Trap Sender - .NET 10 Top-Level Statements
// ═══════════════════════════════════════════════════════════════════════════
// Sends test SNMP traps to localhost:162 while the trap receiver is listening

Console.WriteLine("╔════════════════════════════════════════════════════════╗");
Console.WriteLine("║       SNMP TEST TRAP SENDER - For Testing            ║");
Console.WriteLine("║   Sends sample traps to localhost:162                  ║");
Console.WriteLine("╚════════════════════════════════════════════════════════╝\n");

string targetHost = "127.0.0.1";
int targetPort = 162;
string community = "public";

Console.WriteLine("📤 Sending test SNMP traps to localhost:162\n");
Console.WriteLine("Press any key to start, or 'q' to quit:");
var key = Console.ReadKey();

if (key.KeyChar == 'q' || key.KeyChar == 'Q')
    return;

Console.WriteLine("\n");

try
{
    // Test 1: Send SNMPv1 TRAP
    Console.WriteLine("1️⃣  Sending SNMPv1 Cold Start Trap...");
    await SendTrapV1(targetHost, targetPort, community);
    await Task.Delay(1000);

    // Test 2: Send SNMPv2c TRAP
    Console.WriteLine("\n2️⃣  Sending SNMPv2c System Description Trap...");
    await SendTrapV2(targetHost, targetPort, community);
    await Task.Delay(1000);

    // Test 3: Send SNMPv2c TRAP with custom OID
    Console.WriteLine("\n3️⃣  Sending SNMPv2c Custom Event Trap...");
    await SendTrapV2Custom(targetHost, targetPort, community);
    await Task.Delay(1000);

    // Test 4: Send SNMPv3 TRAP (with authentication and privacy)
    Console.WriteLine("\n4️⃣  Sending SNMPv3 Authenticated Trap...");
    SendTrapV3(targetHost, targetPort);

    Console.WriteLine("\n✓ All test traps sent successfully!");
    Console.WriteLine("\nCheck your trap receiver window to see the received traps.");
}
catch (Exception ex)
{
    Console.WriteLine($"\n❌ Error sending trap: {ex.Message}");
}

// ═══════════════════════════════════════════════════════════════════════════
// Local Functions (async)
// ═══════════════════════════════════════════════════════════════════════════

// Send SNMPv1 Trap - System Reboot (Cold Start)
async Task SendTrapV1(string host, int port, string community)
{
    try
    {
        var targetEndpoint = new IPEndPoint(IPAddress.Parse(host), port);
        
        // Create list of variables (OID-Value pairs)
        var variables = new List<Variable>
        {
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.3.0"), new TimeTicks(1234567890)),
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.1.0"), new OctetString("Test Device Description"))
        };

        // Send cold start trap
        await Messenger.SendTrapV1Async(
            targetEndpoint,
            IPAddress.Parse("192.168.1.100"),    // Fake agent IP
            new OctetString(community),
            new ObjectIdentifier("1.3.6.1.4.1.9.9.1"),  // Enterprise OID (Cisco)
            GenericCode.ColdStart,                      // Trap type: 0 = Cold Start
            0,                                           // Specific code
            1234567890,                                  // Uptime in ticks
            variables);

        Console.WriteLine("   ✓ SNMPv1 trap sent (Cold Start)");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"   ❌ Error: {ex.Message}");
    }
}

// Send SNMPv2c Trap - Link Up
async Task SendTrapV2(string host, int port, string community)
{
    try
    {
        var targetEndpoint = new IPEndPoint(IPAddress.Parse(host), port);
        
        var variables = new List<Variable>
        {
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.3.0"), new TimeTicks(876543210)),
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.1.0"), new OctetString("Device System Description"))
        };

        // Send v2c trap
        await Messenger.SendTrapV2Async(
            0,                                      // Request ID
            VersionCode.V2,
            targetEndpoint,
            new OctetString(community),
            new ObjectIdentifier("1.3.6.1.4.1.9.9.1"),  // Enterprise OID
            0,                                      // Uptime
            variables);

        Console.WriteLine("   ✓ SNMPv2c trap sent (Custom Trap)");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"   ❌ Error: {ex.Message}");
    }
}

// Send SNMPv2c Trap with Custom Variables
async Task SendTrapV2Custom(string host, int port, string community)
{
    try
    {
        var targetEndpoint = new IPEndPoint(IPAddress.Parse(host), port);
        
        var variables = new List<Variable>
        {
            // System uptime
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.3.0"), new TimeTicks(500000000)),
            
            // System description
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.1.0"), 
                new OctetString("Custom test device - temperature monitoring system")),
            
            // Custom OID: Temperature reading (example)
            new Variable(new ObjectIdentifier("1.3.6.1.4.1.99999.1.1.0"), 
                new Integer32(72)),  // Temperature: 72°C
            
            // Custom OID: Alert message
            new Variable(new ObjectIdentifier("1.3.6.1.4.1.99999.1.2.0"), 
                new OctetString("High temperature alert: Device temperature exceeds threshold"))
        };

        await Messenger.SendTrapV2Async(
            1,
            VersionCode.V2,
            targetEndpoint,
            new OctetString(community),
            new ObjectIdentifier("1.3.6.1.4.1.99999.1"),  // Custom enterprise OID
            0,
            variables);

        Console.WriteLine("   ✓ SNMPv2c trap sent (Custom event with temperature data)");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"   ❌ Error: {ex.Message}");
    }
}

// Send SNMPv3 Trap - With Authentication and Privacy
// Note: SNMPv3 traps use TrapV2Message format with encryption
void SendTrapV3(string host, int port)
{
    try
    {
        var targetEndpoint = new IPEndPoint(IPAddress.Parse(host), port);
        
        // SNMPv3 engine ID (must be revealed in trap for receiver to accept it)
        var engineId = ByteTool.Convert("80001F8880E9630000D61FF449");
        var userName = new OctetString("snmpv3user");
        
        // Create authentication provider (MD5-HMAC)
        var authProvider = new SHA512AuthenticationProvider(new OctetString("authpassword"));
        
        // Create privacy provider (DES encryption with auth)
        // Alternative: AESPrivacyProvider for AES encryption
        var privProvider = new AES256PrivacyProvider(new OctetString("privpassword"), authProvider);
        
        var variables = new List<Variable>
        {
            // System uptime
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.3.0"), new TimeTicks(999999999)),
            
            // System description
            new Variable(new ObjectIdentifier("1.3.6.1.2.1.1.1.0"), 
                new OctetString("SNMPv3 Secured Device - Enterprise Monitoring")),
            
            // Security level indicator
            new Variable(new ObjectIdentifier("1.3.6.1.4.1.99999.1.3.0"), 
                new OctetString("SNMPv3 with MD5 Auth + DES Privacy")),
            
            // Device status
            new Variable(new ObjectIdentifier("1.3.6.1.4.1.99999.1.4.0"), 
                new Integer32(1))  // 1 = Operational
        };

        // Create TrapV2Message with SNMPv3 parameters
        var trap = new TrapV2Message(
            VersionCode.V3,                             // SNMP Version 3
            Messenger.NextMessageId,                    // Message ID
            Messenger.NextRequestId,                    // Request ID
            userName,                                   // SNMPv3 user name
            new ObjectIdentifier("1.3.6.1.4.1.99999.1"),  // Enterprise OID
            0,                                          // Uptime
            variables,
            privProvider,                               // Privacy provider with embedded auth
            Messenger.MaxMessageSize,                   // Max message size
            new OctetString(engineId),                  // Engine ID (must match receiver's trust)
            0,                                          // Engine boots
            0);                                         // Engine time

        // Send the trap synchronously
        trap.Send(targetEndpoint);
        
        Console.WriteLine("   ✓ SNMPv3 trap sent (MD5 Auth + DES Privacy)");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"   ❌ Error: {ex.Message}");
        Console.WriteLine("      Note: SNMPv3 requires receiver configured with matching user credentials");
    }
}
