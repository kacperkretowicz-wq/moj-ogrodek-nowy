// Relay pakietu com.unity.ai.assistant w batchmode (19.10.2026).
// RelayService.AutoStart ([InitializeOnLoadMethod] + delayCall) uruchamia proces relay przy kazdym
// starcie edytora, takze w batchmode. Gdy relay nie przejdzie walidacji szyny (np. port zajety przez
// relay innego edytora na tym PC), po ok. 30 s loguje blad "connection.state_change", a Test Framework
// (scisly LogAssert) przypisuje go testowi, ktory akurat trwa - w CI losowy test robi sie czerwony.
// Pakiet przewiduje na to RelayService.SuppressAutoStart(): wywolane z [InitializeOnLoadMethod] zdazy
// przed delayCall pakietu, a relay i tak wstanie leniwie przy pierwszym uzyciu Asystenta.
// Typ jest internal (Unity.AI.Assistant.Editor, wersja "pre"), stad refleksja; brak typu = nic do roboty.
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Ember.EditorTools.AgentAutomation
{
    static class AssistantRelayBatchmode
    {
        const string RelayServiceType = "Unity.Relay.Editor.RelayService, Unity.AI.Assistant.Editor";

        [InitializeOnLoadMethod]
        static void SuppressRelayAutoStart()
        {
            if (!Application.isBatchMode) return;
            var suppress = System.Type.GetType(RelayServiceType)
                ?.GetMethod("SuppressAutoStart", BindingFlags.Public | BindingFlags.Static, null, System.Type.EmptyTypes, null);
            if (suppress == null) return;
            suppress.Invoke(null, null);
            Debug.Log("[AgentAutomation] batchmode: relay Asystenta AI bez autostartu (RelayService.SuppressAutoStart).");
        }
    }
}
