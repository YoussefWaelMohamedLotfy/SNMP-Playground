#:property TargetFramework=net10.0
#:package Lextm.SharpSnmpLib@12.5.7

using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Lextm.SharpSnmpLib.Security;
using System.Net;
using System.Net.Sockets;

// Simple SNMP Trap Receiver using UDP listener
int trapPort = 162; // Default SNMP trap port (requires admin privileges)

Console.WriteLine("╔════════════════════════════════════════════════════════╗");
Console.WriteLine("║        SNMP TRAP RECEIVER - Learning Demo            ║");
Console.WriteLine("║       SharpSnmpLib Demonstration Program              ║");
Console.WriteLine("╚════════════════════════════════════════════════════════╝\n");

Console.WriteLine($"📍 Listening on port {trapPort} for incoming SNMP traps...");
Console.WriteLine("   (Requires Administrator privileges on Windows)");
Console.WriteLine("\n🔍 Waiting for traps. Press Ctrl+C to exit.");
Console.WriteLine("\n📝 Supported Trap Types:");
Console.WriteLine("   • SNMPv1 Traps (Generic, specific trap codes)");
Console.WriteLine("   • SNMPv2c Traps (Community-based)");
Console.WriteLine("   • SNMPv3 Traps (Authenticated, encrypted messages)");
Console.WriteLine("   • INFORM Requests (Acknowledged notifications)\n");

// Create UDP listener to capture SNMP trap messages
UdpClient listener = new(trapPort);
listener.Client.ReceiveTimeout = -1; // Block indefinitely

try
{
    var cancellationTokenSource = new CancellationTokenSource();
    
    // Handle Ctrl+C gracefully
    Console.CancelKeyPress += (s, e) =>
    {
        e.Cancel = true;
        cancellationTokenSource.Cancel();
    };
    
    // Listen for incoming traps
    while (!cancellationTokenSource.Token.IsCancellationRequested)
    {
        try
        {
            // Wait for incoming UDP packet
            IPEndPoint remoteEndPoint = new(IPAddress.Any, 0);
            byte[] receiveBytes = listener.Receive(ref remoteEndPoint);
            
            Console.WriteLine("\n" + new string('═', 75));
            Console.WriteLine($"📨 [TRAP RECEIVED] {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
            Console.WriteLine($"   Source: {remoteEndPoint.Address}:{remoteEndPoint.Port}");
            Console.WriteLine($"   Packet Size: {receiveBytes.Length} bytes");
            
            try
            {
                // Parse the SNMP message
                var message = MessageFactory.ParseMessages(receiveBytes, new UserRegistry())[0];
                
                Console.WriteLine($"   SNMP Version: {message.Version}");
                
                // Extract PDU based on message type
                var pdu = message.Pdu();
                
                // Display trap-specific information
                if (message is TrapV1Message trapV1)
                {
                    Console.WriteLine("\n   [SNMPv1 TRAP Information]");
                    Console.WriteLine($"   ├─ Enterprise OID: {trapV1.Enterprise}");
                    Console.WriteLine($"   ├─ Agent Address: {trapV1.AgentAddress}");
                    Console.WriteLine($"   ├─ Generic Type: {trapV1.Generic}");
                    Console.WriteLine($"   ├─ Specific Code: {trapV1.Specific}");
                    Console.WriteLine($"   └─ Uptime: {trapV1.TimeStamp}");
                }
                else if (message is TrapV2Message trapV2)
                {
                    Console.WriteLine("\n   [SNMPv2c/v3 TRAP Information]");
                }
                else if (message is InformRequestMessage inform)
                {
                    Console.WriteLine("\n   [INFORM REQUEST] (Requires acknowledgment)");
                    // SNMPv3 INFORM messages use authentication and privacy
                    if (message.Version == VersionCode.V3)
                    {
                        Console.WriteLine("   └─ Security Model: SNMPv3 (User-Based Security Model)");
                    }
                }
                
                // Display all variables in the trap
                Console.WriteLine("\n   [Variables Contained in Trap]");
                int varCount = 0;
                foreach (var variable in pdu.Variables)
                {
                    varCount++;
                    Console.WriteLine($"\n   Variable #{varCount}:");
                    Console.WriteLine($"   ├─ OID: {variable.Id}");
                    Console.WriteLine($"   ├─ Value: {variable.Data}");
                    Console.WriteLine($"   └─ Type: {variable.Data.TypeCode}");
                }
                
                Console.WriteLine("\n" + new string('═', 75));
            }
            catch (Exception parseEx)
            {
                Console.WriteLine($"\n   ⚠️  Error parsing SNMP message: {parseEx.Message}");
                Console.WriteLine($"   Raw bytes received: {string.Join(" ", receiveBytes.Take(20))}...");
                Console.WriteLine(new string('═', 75));
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when Ctrl+C is pressed
            break;
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.Interrupted)
        {
            // Expected when shutting down
            break;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] {ex.Message}");
        }
    }
}
finally
{
    listener.Close();
    listener.Dispose();
    Console.WriteLine("\n✓ Trap receiver stopped.");
}
