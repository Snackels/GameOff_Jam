using System;
using System.Collections.Generic;

public class HState {
    public readonly string Name;
    public readonly HState Parent;
    public HState Initial;
    public Action Enter, Exit, Tick;
    public float Time;

    public HState(string name, HState parent = null) {
        Name = name;
        Parent = parent;
        if (parent != null && parent.Initial == null) parent.Initial = this;
    }
}

public class HStateMachine {
    readonly List<HState> _path = new List<HState>();
    bool _changed;

    public HState Leaf => _path.Count > 0 ? _path[_path.Count - 1] : null;
    public bool IsIn(HState s) => _path.Contains(s);
    public string PathName => string.Join(" / ", _path.ConvertAll(s => s.Name));

    public void Go(HState target) {
        var chain = new List<HState>();
        for (var s = target; s != null; s = s.Parent) chain.Insert(0, s);
        int targetDepth = chain.Count - 1;
        while (chain[chain.Count - 1].Initial != null) chain.Add(chain[chain.Count - 1].Initial);

        int keep = 0;
        while (keep < _path.Count && keep < chain.Count && _path[keep] == chain[keep]) keep++;
        if (keep > targetDepth) keep = targetDepth;

        for (int i = _path.Count - 1; i >= keep; i--) _path[i].Exit?.Invoke();
        _path.RemoveRange(keep, _path.Count - keep);
        for (int i = keep; i < chain.Count; i++) {
            chain[i].Time = 0;
            _path.Add(chain[i]);
            chain[i].Enter?.Invoke();
        }
        _changed = true;
    }

    public void Tick(float dt) {
        for (int i = 0; i < _path.Count; i++) _path[i].Time += dt;
        _changed = false;
        for (int i = 0; i < _path.Count; i++) {
            _path[i].Tick?.Invoke();
            if (_changed) return;
        }
    }
}
