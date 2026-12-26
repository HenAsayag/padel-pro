using NUnit.Framework;
using Padel;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

/// <summary>What a SHIELD TV reports: two parts of the system that call themselves gamepads, then the pad in the hand.</summary>
public class PadsTests
{
    const string System = "{\"deviceDescriptor\":\"d76b\",\"productId\":256,\"vendorId\":6353,\"isVirtual\":false,\"inputSources\":1793,\"motionAxes\":[]}";
    const string DualSense = "{\"deviceDescriptor\":\"f400\",\"productId\":3302,\"vendorId\":1356,\"isVirtual\":false,\"inputSources\":16778513,\"motionAxes\":[0,1,11,17,23,18,22,14,15,16]}";
    static Gamepad Add(string name, string caps) => (Gamepad)InputSystem.AddDevice(new InputDeviceDescription { interfaceName = "Android", deviceClass = "AndroidGameController", product = name, capabilities = caps });

    [Test] public void ThePadInTheHandIsThePlayer()
    {
        var a = Add("virtual-search", System); var b = Add("shield-ask-remote", System); var pad = Add("DualSense Wireless Controller", DualSense);
        try
        {
            CollectionAssert.Contains(Gamepad.all, a); CollectionAssert.DoesNotContain(Pads.All, a); CollectionAssert.DoesNotContain(Pads.All, b); CollectionAssert.Contains(Pads.All, pad);
            a.MakeCurrent(); Assert.AreNotEqual(a, Pads.Used);
        }
        finally { InputSystem.RemoveDevice(a); InputSystem.RemoveDevice(b); InputSystem.RemoveDevice(pad); }
        CollectionAssert.DoesNotContain(Pads.All, pad);
    }
    [Test] public void OtherSystemsAndUnknownPadsStay()
    {
        Assert.IsTrue(Pads.Real("XInput", "{}")); Assert.IsTrue(Pads.Real(null, null)); Assert.IsTrue(Pads.Real("Android", "")); Assert.IsTrue(Pads.Real("Android", "not json"));
        Assert.IsTrue(Pads.Real("Android", DualSense)); Assert.IsFalse(Pads.Real("Android", System)); Assert.IsFalse(Pads.Real("Android", "{\"inputSources\":1793}"));
    }
}
