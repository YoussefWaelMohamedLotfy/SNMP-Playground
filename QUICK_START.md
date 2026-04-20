# SNMP Demo - Quick Start Guide

## 🚀 Fast Track: Get It Running in 2 Minutes

### Step 1: Run as Administrator
The trap receiver needs admin privileges to use port 162.

**Windows:**
```bash
# Open PowerShell
# Right-click → "Run as Administrator"
```

**Navigate to project:**
```bash
cd C:\Users\youss\OneDrive\Desktop\searxng\SNMPDemo
```

### Step 2: Start the Trap Receiver

**Window 1 (Receiver):**
```bash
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

✅ **Receiver is now listening!**

### Step 3: Send Test Traps

**Window 2 (Sender):**

Create a simple test script. Edit `Program.cs` temporarily to only run the sender:

```csharp
// In your SNMPDemo folder, create a test file or run:
// dotnet new console -n TrapSenderTest
// Then use the TrapSender.cs code provided
```

Or use **Net-SNMP command line** (if you have it):

```bash
# Send a test SNMPv2c trap
snmptrap -v 2c -c public 127.0.0.1:162 0 1.3.6.1.2.1.1 1.3.6.1.2.1.1.1.0 s "Test alert message"
```

Or use **PowerShell** to send UDP trap manually:

```powershell
# You'll need to craft the binary SNMP packet (complex)
# Easier: use the TrapSender.cs application
```

### Step 4: See the Results!

**Window 1 (Receiver)** will display:
```
═══════════════════════════════════════════════════════════════════════════
📨 [TRAP RECEIVED] 2026-04-20 14:32:15.243
   Source: 127.0.0.1:12345
   Packet Size: 45 bytes

   SNMP Version: V2

   [SNMPv2c/v3 TRAP Information]

   [Variables Contained in Trap]

   Variable #1:
   ├─ OID: 1.3.6.1.2.1.1.3.0
   ├─ Value: 1234567890
   └─ Type: TimeTicks

   Variable #2:
   ├─ OID: 1.3.6.1.2.1.1.1.0
   ├─ Value: Test Device Description
   └─ Type: OctetString

═══════════════════════════════════════════════════════════════════════════
```

---

## 🔧 Configuration Options

### Change Port (if 162 doesn't work)

**In Program.cs, line 7:**
```csharp
int trapPort = 162;  // ← Change this
int trapPort = 10162;  // Use non-privileged port
```

Then run again:
```bash
dotnet run
```

### Change Community String

The receiver accepts traps from ANY community string. To restrict:

```csharp
// Add validation (edit at line ~65)
if (remoteEndPoint.Address.ToString() != "192.168.1.100")
{
    continue;  // Ignore traps from other sources
}
```

---

## 🧪 Test Cases to Try

### Test 1: SNMPv1 Cold Start (System Reboot)
```
Expected Output:
   [SNMPv1 TRAP Information]
   ├─ Enterprise OID: 1.3.6.1.4.1.9.9.1
   ├─ Agent Address: 192.168.1.100
   ├─ Generic Type: 0 (Cold Start)
   └─ Specific Code: 0
```

### Test 2: SNMPv2c Link Down
```
Expected Output:
   [SNMPv2c/v3 TRAP Information]
   
   [Variables Contained in Trap]
   Variable #1: ifIndex = 5
   Variable #2: ifName = "Ethernet0/0"
   Variable #3: ifOperStatus = 2 (down)
```

### Test 3: Custom Enterprise Trap
```
Expected Output:
   Packet contains custom OIDs:
   1.3.6.1.4.1.12345.1.1.0 = "Custom Alert"
```

---

## 🐛 Troubleshooting

### ❌ "Address already in use"

**Problem:** Port 162 is in use by another process

**Solution:**
```powershell
# Find what's using port 162
netstat -ano | findstr :162

# Kill the process (replace PID with actual process ID)
taskkill /PID 1234 /F

# Or just use a different port (see Configuration above)
```

### ❌ "Access Denied"

**Problem:** Not running as Administrator

**Solution:**
```powershell
# Restart PowerShell as Administrator
# Then try again
```

### ❌ "No traps received"

**Problem:** No device is sending traps

**Solution 1:** Use the test sender
```bash
# Run TrapSender.cs in another window
dotnet run TrapSender.cs
```

**Solution 2:** Configure your device to send traps
- Check device IP settings
- Verify it's configured to send traps to your computer's IP
- Verify port 162 is not blocked by firewall

### ❌ "Can't parse SNMP message"

**Problem:** Received data isn't valid SNMP

**Solution:**
- Verify sender is using correct community string
- Confirm it's actual SNMP data (not random UDP packets)
- Check SharpSnmpLib is correctly installed

---

## 📊 Monitoring Real Devices

### Step 1: Find a Device to Monitor

Common devices that send SNMP traps:
- Network switches (Cisco, Juniper, HP, etc.)
- Routers
- Printers
- Servers (with SNMP agent installed)
- Storage arrays (NAS, SAN)

### Step 2: Configure Device

**Example: Cisco Switch**
```
configure terminal
snmp-server community public
snmp-server host 192.168.1.50 public
exit
```
(Replace `192.168.1.50` with your trap receiver's IP)

### Step 3: Start Receiving

```bash
dotnet run
```

Your receiver will start displaying real traps from the device!

---

## 📝 Next Steps

1. **Read SNMP_LEARNING_GUIDE.md** for detailed concepts
2. **Test with TrapSender.cs** to understand message structure
3. **Add logging** to save traps to file
4. **Add parsing** for specific OIDs you care about
5. **Add alerting** (email, Slack, database)

---

## 🎓 Learning Path

**Beginner:**
- ✅ Run receiver
- ✅ Send test traps
- ✅ Understand OID structure
- ✅ Recognize trap types

**Intermediate:**
- ⬜ Parse specific OIDs
- ⬜ Filter traps by source
- ⬜ Add database logging
- ⬜ Create alert rules

**Advanced:**
- ⬜ Implement SNMPv3 encryption
- ⬜ Build trap dashboard
- ⬜ Create trap workflow (auto-response)
- ⬜ Integrate with monitoring system (Nagios, Zabbix, etc.)

---

## 💡 Tips & Tricks

**Tip 1: Monitor Multiple Devices**
```csharp
// Log source IP and add logic to handle different devices
Console.WriteLine($"From: {remoteEndPoint.Address}");
```

**Tip 2: Filter by Enterprise OID**
```csharp
// Only handle Cisco traps
if (trapV1.Enterprise.ToString().StartsWith("1.3.6.1.4.1.9."))
{
    // Handle Cisco-specific logic
}
```

**Tip 3: Real-time Dashboard**
```csharp
// Clear screen and redraw stats
Console.Clear();
Console.WriteLine($"Traps received: {trapCount}");
Console.WriteLine($"Active alerts: {alertCount}");
```

---

## 🎯 Success Checklist

- ✅ Program runs without errors
- ✅ Listening message appears
- ✅ Can send test traps
- ✅ Receiver displays trap data
- ✅ Can identify OIDs and values
- ✅ Understand SNMPv1 vs v2c structure
- ✅ Ready to monitor real devices

🎉 **Congratulations! You now understand SNMP traps!**

---

## Support & Resources

**If stuck:**
1. Re-read SNMP_LEARNING_GUIDE.md
2. Check troubleshooting section above
3. Verify admin privileges
4. Verify port 162 is available
5. Check device is actually sending traps

**Documentation:**
- SharpSnmpLib: https://docs.sharpsnmp.com/
- SNMP Overview: https://en.wikipedia.org/wiki/Simple_Network_Management_Protocol
- OID Lookup: https://www.alvestrand.no/objectid/top.html
