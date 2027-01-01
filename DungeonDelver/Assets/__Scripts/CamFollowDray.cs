using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Slides the camera over when Dray enters another room.
[RequireComponent( typeof(InRoom) )]
public class CamFollowDray : MonoBehaviour {
    static public bool TRANSITIONING { get; private set; }

    [Header( "Inscribed" )]
    public float transTime = 0.5f;

    private InRoom inRm;
    private Vector3 p0, p1;
    private float transStart;

    void Awake() {
        inRm = GetComponent<InRoom>();
        TRANSITIONING = false;
    }

    void Update() {
        if ( TRANSITIONING ) {
            float u = ( Time.time - transStart ) / transTime;
            if ( u >= 1 ) {
                u = 1;
                TRANSITIONING = false;
            }
            transform.position = ( 1 - u ) * p0 + u * p1;
        } else {
            if ( Dray.IFM.roomNum != inRm.roomNum ) {
                TransitionTo( Dray.IFM.roomNum );
            }
        }
    }

    void TransitionTo( Vector2 rm ) {
        p0 = transform.position;
        inRm.roomNum = rm;                                          // this sets z to 0 ...
        p1 = transform.position + ( Vector3.back * 10 );            // ... so z is put back here
        transform.position = p0;

        transStart = Time.time;
        TRANSITIONING = true;
    }
}
