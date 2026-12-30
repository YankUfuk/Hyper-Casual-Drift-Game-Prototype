using UnityEngine;

[CreateAssetMenu(fileName = "NewCar", menuName = "Shop/New Car")]
public class CarData : ScriptableObject
{
    public string carName;
    public GameObject carModelPrefab; 
    [Tooltip("How this car drives. The fields below are only shown in the shop and do not affect driving.")]
    public VehicleHandling handling;
    public float carSpeed;
    public float maxSpeed;
    public float steeringAngle;
    public float dragAmount; 
    public float tractionForce; 
    public float driftFactor; 
    public float steeringSpeed;
    public bool isBought;
    public float angleThreshold; 
    public int price; 
}