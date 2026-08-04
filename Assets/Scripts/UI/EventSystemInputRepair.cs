using UnityEngine;
using UnityEngine.EventSystems;

namespace RoadSafetyLearningGame.UI
{
    public sealed class EventSystemInputRepair : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RepairAfterSceneLoad()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            }

            StandaloneInputModule oldModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (oldModule == null)
            {
                oldModule = eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }

            oldModule.enabled = true;
        }
    }
}
