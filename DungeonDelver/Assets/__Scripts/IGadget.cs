// A tool that Dray can use with the gadget key.
public interface IGadget {
    // Starts using it; tDoneCallback is called when Dray may move again. False if it can't be used now.
    bool GadgetUse( Dray tDray, System.Func<IGadget, bool> tDoneCallback );
    // Dray was interrupted (hit by an enemy). False if the gadget doesn't let itself be interrupted.
    bool GadgetCancel();
    string name { get; }
}
