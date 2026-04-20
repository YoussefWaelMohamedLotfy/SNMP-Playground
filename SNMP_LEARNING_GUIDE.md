# SNMP Trap Receiver - Learning Guide

## What is SNMP?

**SNMP (Simple Network Management Protocol)** is an industry-standard protocol for monitoring and managing network devices. Think of it as a "health check" system for your network infrastructure.

### Key Concepts

#### 1. **Agents & Managers**
- **Agent**: Software running ON a device (server, router, printer) that collects and reports data
- **Manager**: Your application that listens to agents and acts on their information
- **Your Role**: You're building the MANAGER (the receiver of information)

#### 2. **SNMP Operations**

| Operation | Who Initiates | Use Case | Example |
|-----------|--------------|----------|---------|
| **GET** | Manager → Agent | Request specific data | "What's the CPU usage?" |
| **SET** | Manager → Agent | Change device settings | "Set the password" |
| **TRAP** | Agent → Manager | Alert about problems | "Temperature too high!" |
| **INFORM** | Agent → Manager | Like TRAP but with acknowledgment | Guaranteed delivery |

#### 3. **OID (Object Identifier)**
- Unique address for each piece of network data
- Hierarchical notation like file paths: `1.3.6.1.2.1.1.1.0`
- Each number in the path represents a node in the MIB tree
- Example common OIDs:
  - `1.3.6.1.2.1.1.1.0` = System Description
  - `1.3.6.1.2.1.1.3.0` = System Uptime
  - `1.3.6.1.2.1.25.3.2.1.5.1` = CPU Load

#### 4. **MIB (Management Information Base)**
- Database of all available OIDs on a device
- Like a "catalog" of what you can monitor
- Each manufacturer defines their own MIBs
- You can read MIB files to know what OIDs are available

#### 5. **SNMP Versions**

| Version | Year | Features | Community | Security |
|---------|------|----------|-----------|----------|
| **v1** | 1988 | Basic GET, SET, TRAP | Public/Private | Basic (community strings) |
| **v2c** | 1993 | Improved error handling | Public/Private | Still basic |
| **v3** | 2002 | User-based, encrypted | N/A | Strong (encryption + auth) |

---

## Understanding SNMP Traps

### What is a TRAP?

A **TRAP** is an **unsolicited message** sent BY an agent TO a manager when something happens:

```
Device (Agent)                           Your App (Manager)
     │                                         │
     │─────── "Temperature too high!" ───────>│
     │  (unsolicited alert)                    │
     │                                     Process &
     │                                     Display
```

### TRAP vs INFORM

| TRAP | INFORM |
|------|--------|
| Fire and forget | Requires acknowledgment |
| No guarantee delivery | Guaranteed delivery |
| Less overhead | More overhead |
| Common for alarms | Important critical alerts |

### SNMPv1 TRAP Structure

```
┌─ Trap Message
  ├─ Enterprise OID        (Manufacturer ID, e.g., Cisco = 1.3.6.1.4.1.9)
  ├─ Agent Address         (IP of device sending trap)
  ├─ Generic Trap Type     (0=Cold Start, 1=Warm Start, 2=Link Down, etc.)
  ├─ Specific Code         (Custom code defined by manufacturer)
  ├─ Timestamp             (How long device has been up)
  └─ Variables             (OID-Value pairs with the actual data)
```

### SNMPv2/v3 TRAP Structure (Simplified)

```
┌─ Trap Message
  ├─ Version Code          (v2c or v3)
  ├─ Variables             (OID-Value pairs)
  │  ├─ 1.3.6.1.2.1.1.3.0 → TimeTicks (uptime)
  │  ├─ 1.3.6.1.2.1.1.1.0 → OctetString (description)
  │  └─ ... (more variables)
  └─ [For v3] Authentication & Encryption
```

---

## How to Use These Programs

### Prerequisites

1. **Windows Admin Privileges** - Port 162 requires admin access
   - Run PowerShell as Administrator
   - Then run your program

2. **Alternatively** - Use a higher port (e.g., 10162) by editing Program.cs
   ```csharp
   int trapPort = 10162;  // Change from 162
   ```

### Running the Receiver

```bash
# Open PowerShell as Administrator
# Navigate to SNMPDemo folder
cd C:\Users\youss\OneDrive\Desktop\searxng\SNMPDemo

# Run the trap receiver
dotnet run
```

You should see:
```
╔════════════════════════════════════════════════════════╗
║        SNMP TRAP RECEIVER - Learning Demo            ║
║       SharpSnmpLib Demonstration Program              ║
╚════════════════════════════════════════════════════════╝

📍 Listening on port 162 for incoming SNMP traps...
   (Requires Administrator privileges on Windows)

🔍 Waiting for traps. Press Ctrl+C to exit.
```

### Testing with the Trap Sender

**In a SECOND PowerShell/Terminal window (also as Admin)**:

```bash
cd C:\Users\youss\OneDrive\Desktop\searxng\SNMPDemo

# Compile and run the sender
dotnet run --project . TrapSender
```

Or if you want to send traps directly using .NET:
```bash
# Create a separate Program.cs for just the sender
# Then run: dotnet run TrapSender.cs
```

---

## Real-World SNMP Traps You'll Encounter

### Network Device Examples

#### 1. **Router/Switch Link Down Alert**
```
Enterprise OID: 1.3.6.1.4.1.9.9.9        (Cisco)
Generic Type:  2 (linkDown)
Variables:
  - Interface Index: 5
  - Interface Name: "Ethernet0/0"
  - Interface Speed: 1000000000 (1 Gbps)
```

#### 2. **Server CPU Temperature Alert**
```
Enterprise OID: 1.3.6.1.4.1.674.10892     (Dell)
Generic Type:  6 (enterpriseSpecific)
Specific Code: 1001
Variables:
  - Temperature Value: 85 (Celsius)
  - Threshold: 80
  - Alert Message: "CPU temperature exceeds safe limit"
```

#### 3. **Disk Space Warning**
```
Enterprise OID: 1.3.6.1.4.1.2578          (VMware)
Generic Type:  6 (enterpriseSpecific)
Specific Code: 5001
Variables:
  - Disk Name: "/var"
  - Disk Used: 95 (percent)
  - Free Space: 2 GB
```

---

## Code Walkthrough: Program.cs

### 1. **Creating the UDP Listener**
```csharp
UdpClient listener = new UdpClient(trapPort);
```
- Listens on UDP port 162 (standard SNMP trap port)
- UDP is stateless - each message is independent

### 2. **Receiving Raw Bytes**
```csharp
byte[] receiveBytes = listener.Receive(ref remoteEndPoint);
```
- Captures raw binary SNMP packet
- `remoteEndPoint` tells us who sent it

### 3. **Parsing SNMP Message**
```csharp
var message = MessageFactory.ParseMessages(receiveBytes, new UserRegistry())[0];
```
- Converts binary data into SNMP message objects
- Handles different SNMP versions automatically
- Validates message format

### 4. **Extracting Variables**
```csharp
foreach (var variable in pdu.Variables)
{
    Console.WriteLine($"OID: {variable.Id}");
    Console.WriteLine($"Value: {variable.Data}");
    Console.WriteLine($"Type: {variable.Data.TypeCode}");
}
```
- Each variable is an OID with its value
- `TypeCode` tells you the data type (Integer, String, Counter, etc.)

---

## Common SNMP Data Types

| Type | Example | Use Case |
|------|---------|----------|
| **Integer** | 42 | Counters, measurements |
| **Counter** | 1234567 | Packets sent, errors |
| **Gauge** | 75 | Temperature, CPU % |
| **TimeTicks** | 3600000 | System uptime |
| **OctetString** | "Device Name" | Text descriptions |
| **Object ID** | 1.3.6.1.2.1.1.1 | References to other OIDs |
| **IPAddress** | 192.168.1.1 | IP addresses |
| **Opaque** | Binary data | Arbitrary data |

---

## Advanced: Parsing Specific OIDs

Once you have the trap, you might want to act on it:

```csharp
// Example: Alert on high CPU
foreach (var variable in pdu.Variables)
{
    if (variable.Id.ToString() == "1.3.6.1.2.1.25.3.2.1.5.1") // CPU OID
    {
        if (variable.Data is Integer32 cpuUsage && cpuUsage > 80)
        {
            Console.WriteLine("🚨 CRITICAL: CPU usage too high!");
            SendEmail("admin@example.com");
            LogToDatabase(variable);
        }
    }
}
```

---

## Troubleshooting

### Issue: "Address already in use"
**Cause**: Port 162 is already in use  
**Solution**: 
- Use a different port: `int trapPort = 10162;`
- Or kill process using port: `netstat -ano | findstr :162`

### Issue: "Access Denied"
**Cause**: Port 162 requires admin privileges  
**Solution**: 
- Run PowerShell as Administrator
- Or use port > 1024 (10162)

### Issue: "Timeout waiting for trap"
**Cause**: No device is sending traps  
**Solution**: 
- Use `TrapSender.cs` to send test traps
- Or configure your network device to send traps to this machine

### Issue: "Can't parse SNMP message"
**Cause**: Message is corrupted or not SNMP  
**Solution**: 
- Check community string matches
- Verify device is configured to send to your IP/port

---

## Next Steps: Real Implementation

### 1. **Add Persistence**
```csharp
// Log traps to file
File.AppendAllText("traps.log", 
    $"{DateTime.Now}: {message.Version} trap from {remoteEndPoint.Address}");
```

### 2. **Add Filtering**
```csharp
// Only alert on critical traps
if (trapV1.Generic == GenericCode.ColdStart)
{
    Console.Beep();  // Alarm!
}
```

### 3. **Add Database Storage**
```csharp
// Store in database for analysis
db.Traps.Add(new TrapRecord 
{ 
    Source = remoteEndPoint.Address,
    Timestamp = DateTime.Now,
    OIDs = message.ToString()
});
```

### 4. **Add Email Alerts**
```csharp
// Send email on critical traps
if (IsCritical(message))
{
    SendEmailAlert("admin@company.com", message);
}
```

---

## Reference Resources

- **SharpSnmpLib Docs**: https://docs.sharpsnmp.com/
- **SNMP RFC 1157** (SNMPv1): https://tools.ietf.org/html/rfc1157
- **SNMP RFC 3416** (SNMPv2c): https://tools.ietf.org/html/rfc3416
- **Common OID Database**: https://oidref.com/
- **MIB Browser**: http://www.snmpsoft.com/mibbrowser.html

---

## Key Takeaways

✅ **SNMP Traps** are unsolicited alerts from devices  
✅ **Port 162** is the standard SNMP trap receiver port  
✅ **UDP** is used for SNMP (stateless, fast)  
✅ **OIDs** uniquely identify what data is being sent  
✅ **Variables** contain the actual data values  
✅ **Multiple versions** (v1, v2c, v3) have different features  
✅ **SharpSnmpLib** handles the parsing for you  

Good luck learning SNMP! 🚀
