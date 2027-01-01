using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Draws an IFacingMover gently onto the nearest grid line while it walks, which makes it easy to get through doors.
public class GridMove : MonoBehaviour {
    private IFacingMover mover;

    void Awake() {
        mover = GetComponent<IFacingMover>();
        if ( mover == null ) {
            Debug.LogError( "Cannot find IFacingMover on " + gameObject.name );
        }
    }

    void FixedUpdate() {
        if ( !mover.moving ) return;
        int facing = mover.GetFacing();
        bool horizontal = ( facing == 0 || facing == 2 );

        Vector2 posIR = mover.posInRoom;
        Vector2 posIRGrid = mover.GetGridPosInRoom();

        // How far off the line is it, across the direction of movement?
        float delta = horizontal ? posIRGrid.y - posIR.y : posIRGrid.x - posIR.x;
        if ( delta == 0 ) return;

        float gridAlignSpeed = mover.GetSpeed() * Time.fixedDeltaTime;
        gridAlignSpeed = Mathf.Min( gridAlignSpeed, Mathf.Abs( delta ) );
        if ( delta < 0 ) gridAlignSpeed = -gridAlignSpeed;

        if ( horizontal ) {
            posIR.y += gridAlignSpeed;
        } else {
            posIR.x += gridAlignSpeed;
        }

        mover.posInRoom = posIR;
    }
}
