using UnityEngine;

namespace RoadSafetyLearningGame.Level1
{
    public sealed class Level1PlayerCollisionRelay : MonoBehaviour
    {
        [SerializeField] private TrafficLightLevelController controller;

        public void Configure(TrafficLightLevelController value)
        {
            controller = value;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Level1TrafficVehicle vehicle = other.GetComponentInParent<Level1TrafficVehicle>();
            if (controller != null && vehicle != null)
            {
                controller.NotifyVehicleCollision(vehicle);
            }
        }
    }
}
