mergeInto(LibraryManager.library, {
  // IMGUI confirms buttons on mouse-up, after Unity has processed that browser event.
  // Use the current activation now so the player need not fire to capture the pointer.
  BrassCapture: function () {
    var canvas=Module.canvas;
    Module.brassDenied=false;
    if (!canvas.requestPointerLock || document.pointerLockElement===canvas) return;
    try {
      var pending=canvas.requestPointerLock();
      if (pending && pending.catch) pending.catch(function(){ Module.brassDenied=true; });
    } catch (_) { Module.brassDenied=true; }
  },
  BrassPointer: function () {
    if (document.pointerLockElement===Module.canvas) return 1;
    return (!Module.canvas.requestPointerLock || Module.brassDenied) ? -1 : 0;
  },
  // Read standard-mapped pads directly, including those paired before WebGL finished loading.
  BrassReadPad: function (out) {
    var pads;
    try { pads = navigator.getGamepads && navigator.getGamepads(); } catch (_) { return -1; }
    if (!pads) return -1;
    var selected=null, mask=0;
    for (var i=0;i<pads.length;i++) {
      var p=pads[i];
      if (!p || !p.connected || p.mapping!=="standard" || p.axes.length<4 || p.buttons.length<16) continue;
      var keys=0;
      for(var j=0;j<16;j++) if(p.buttons[j].value>((j===6 || j===7) ? .24:.5)) keys|=1<<j;
      if (!selected || p.index===Module.brassPad || keys || p.axes.some(function(v){return Math.abs(v)>.28;})) {
        selected=p; mask=keys;
        if(keys) break;
      }
    }
    if(!selected) return -1;
    Module.brassPad=selected.index;
    for(var k=0;k<4;k++) HEAPF32[(out>>2)+k]=selected.axes[k];
    return mask;
  },
  BrassPixels: function(height) {
    var canvas=Module.canvas;
    var apply=function(){
      var rect=canvas.getBoundingClientRect();
      if(rect.height>0)Module.devicePixelRatio=height>0?height/rect.height:window.devicePixelRatio||1;
    };
    if(Module.brassResize)window.removeEventListener("resize",Module.brassResize);
    Module.brassResize=apply;window.addEventListener("resize",apply);
    apply();window.dispatchEvent(new Event("resize"));
  },
  SyncBrassfall: function () {
    FS.syncfs(false, function (err) { if (err) console.error(err); });
  }
});
