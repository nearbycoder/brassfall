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
