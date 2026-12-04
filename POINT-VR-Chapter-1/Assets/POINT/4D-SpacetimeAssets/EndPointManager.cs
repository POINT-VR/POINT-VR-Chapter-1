using System.Collections.Generic;
using M = System.Math;
using UnityEngine;

/// <summary>
/// Accessed by Scene1Manager to spawn a set of endpoints arround a mass, allowing for snap motion along a lattice grid
/// </summary>
public class EndPointManager : MonoBehaviour
{

    [SerializeField]
    private EndPoint endPointPrefab;

    [SerializeField]
    private DynamicAxis dynamicAxisPrefab;

    [Header("Endpoint guiding arrow")]
    [SerializeField] private GameObject examplePathEndpointContainer = null;
    [SerializeField] private EndpointGuideArrow guideArrow = null;
    public EndpointGuideArrow GuideArrow
    {
        get
        {
            return guideArrow;
        }
    }
    [SerializeField] private float distanceThreshold = 0.001f;

    /// <summary>
    /// The mass object which snaps to endpoints
    /// </summary>
    private GameObject massObject;

    /// <summary>
    /// Contains all the EndPoints around the mass.
    /// </summary>
    private List<EndPoint> endPoints = new List<EndPoint>();

    /// <summary>
    /// List of 3-vectors that the mass object has passed through.
    /// </summary>
    private List<Vector3> endPath = new List<Vector3>();

    /// <summary>
    /// List of 3-vectors that the mass object passed through during first complete attempt (used for comparison to second attempt)
    /// </summary>
    private List<Vector3> comparePoints = new List<Vector3>();
    /// <summary>
    /// Saves the refrence to the axis object.
    /// </summary>
    private DynamicAxis dynamicAxis;

    /// <summary>
    /// The distance between any two adjacent endpoints.
    /// </summary>
    private float dist = 1.0f;

    /// <summary>
    /// The current index of the endpoint that the player is at, if they are following the example path (set to -1 otherwise)
    /// </summary>
    private int currentExamplePathIndex = 0;

    private bool isActive = false;
    private bool pathDone = false;
    private bool moveLimit = false;
    private bool inRange = true;

    void Update() //checks if any of the endpoints are triggered and respawns them in the new location
    {
        if (!isActive)
        {
            return;
        }
        bool triggered = false;
        bool samePath = false;
        foreach (var endPoint in endPoints)
        {
            if(endPoint.WasTriggered())
            {
                // checking if move limit has been reached (it says >10 but because of the fact that this updates one late this actually activates at 12 turns)
                if (endPath.Count > 10 && massObject.transform.position != new Vector3(3,1,2) * dist)
                {
                    moveLimit = true;
                }
                var pos = massObject.transform.position;
                // makes sure player is in range
                if (pos.x < -3 || pos.x > 5 || pos.y < -3 || pos.y > 5 || pos.z < -3 || pos.z > 5)
                {
                    inRange = false;
                    triggered = false;
                    break;
                }
                if (pos != new Vector3(0,0,0) || endPath.Count > 0) // Adds endpoint to endPath list if it is triggered and is not the origin in the beginning
                {
                    endPath.Add(new Vector3((int) (M.Round(pos.x)), (int) (M.Round(pos.y)), (int) (M.Round(pos.z))));
                }                
                if (comparePoints.Count < 1 && currentExamplePathIndex >= 0 && examplePathEndpointContainer != null && currentExamplePathIndex < examplePathEndpointContainer.transform.childCount) // Check if endpoint is next in example path on first iteration (for arrow display)
                {
                    if (Vector3.Distance(endPoint.transform.position, examplePathEndpointContainer.transform.GetChild(currentExamplePathIndex).position) < distanceThreshold)
                    {
                        currentExamplePathIndex += 1;
                        if (guideArrow != null && currentExamplePathIndex < examplePathEndpointContainer.transform.childCount)
                        {
                            guideArrow.CurrentEndpointPos = examplePathEndpointContainer.transform.GetChild(currentExamplePathIndex).transform.position;
                        }
                    }
                    else
                    {
                        currentExamplePathIndex = -1;
                        guideArrow.gameObject.SetActive(false);
                    }
                }
                if (comparePoints.Count >= 1 && endPath.Count >= 1 && moveLimit == false) // Makes sure comparison is only done on the second go-through, and when
                {                                                                        // the player has not had their previous run go over 12 moves, if it has
                    samePath = true;                                                     // then we just let them take whatever path they want the second time
                    for (int i = 0; i < endPath.Count && i < comparePoints.Count; i++)
                    {
                        if (endPath[i] != comparePoints[i])
                        {
                            samePath = false; // sets samePath to false if any of the points up to this point do not match (AKA different path)

                            if (guideArrow.gameObject.activeSelf)
                            {
                                guideArrow.gameObject.SetActive(false); // Guide arrow should only be active once on second iteration
                            }

                            break;
                        }
                    }
                }
                if (samePath == false) // triggers the Endpoints respawning if this is indeed a different path
                {
                    triggered = true;
                    endPoint.ResetTrigger();
                    break;
                }
                endPath.RemoveAt(endPath.Count - 1); // removes endPoint if it is part of the same path
            }
        }
        if (triggered)
        {
            Destroy();
            Spawn();
        } else if (inRange == false) { // checks if player is in range, if not moves back to origin
            if (comparePoints.Count <= 1) { // resets the move limit if this is the first part of the activity, if it is the second part
                moveLimit = false;          // then it does not to make player still have to abide by not following the previous path
            }
            massObject.transform.position = new Vector3(0,0,0);
            endPath = new List<Vector3>();  
            inRange = true;
        } else if (samePath == true) { // if it is the samePath, the mass snaps back to the previous point
            if (endPath.Count > 0) 
            {
                massObject.transform.position = endPath[endPath.Count - 1];
            } else {
                massObject.transform.position = new Vector3(0,0,0);
            }
        }
    }
    void Spawn()
    {
        var pos = massObject.transform.position;
        // Checking if the target location has been reached (3, 1, 2)
        if (pos == new Vector3(3,1,2) * dist)
        {
            pathDone = true;
            Deactivate();
            return;
        }
        for (int i = 0; i <= 2; i++)
        {
            for (int j = -1; j <= 1; j+=2)
            {
                var newPos = new Vector3();
                if (i == 0)
                {
                    newPos = pos + new Vector3(j, 0, 0) * dist;
                } else if (i == 1)
                {
                    newPos = pos + new Vector3(0, j, 0) * dist;
                } else
                {
                    newPos = pos + new Vector3(0, 0, j) * dist;
                }
                var newEndPoint = Instantiate(endPointPrefab,newPos, Quaternion.identity, this.transform);
                newEndPoint.Deactivate();
                newEndPoint.SetMass(massObject.gameObject);
                newEndPoint.SetTriggerDistance(dist/2); //To prevent a mass object snapping to multiple Endpoints
                newEndPoint.Activate();
                endPoints.Add(newEndPoint);
                
            }
        }
        dynamicAxis = Instantiate(dynamicAxisPrefab, pos, Quaternion.identity, this.transform);
        dynamicAxis.AxisLength(0.8f);

    }

    void Destroy()
    {
        foreach (var endPoint in endPoints)
        {
            Destroy(endPoint.gameObject);
        }
        endPoints.Clear();
        if (dynamicAxis != null)
        {
            Destroy(dynamicAxis.gameObject);
        }
    }

    //Public member functions
    public void Activate()
    {
        endPath = new List<Vector3>();
        Spawn();
        isActive = true;

        if (examplePathEndpointContainer != null && guideArrow != null)
        {
            guideArrow.gameObject.SetActive(true);

            if (comparePoints.Count < 1) // First round (follow example path)
            {
                guideArrow.CurrentEndpointPos = examplePathEndpointContainer.transform.GetChild(currentExamplePathIndex).transform.position;
            }
            else // Second round (different path)
            {
                guideArrow.CurrentEndpointPos = comparePoints[0].Equals(Vector3.right) ? Vector3.up : Vector3.right;
            }
        }
    }

    public void Deactivate()
    {
        Destroy();
        isActive = false;
        if (guideArrow != null)
        {
            guideArrow.gameObject.SetActive(false);
        }
    }

    public void SetMass(GameObject obj)
    {
        Destroy();
        massObject = obj;
    }

    public bool Status()
    {
        return isActive;
    }

    public List<Vector3> GetPath() {
        return endPath;
    }

    public bool PathStatus()
    {
        return pathDone;
    }

    public void setComparisonPath(List<Vector3> l) 
    {
        comparePoints = l;
    }
    public bool limitReached()
    {
        return moveLimit;
    }
}
