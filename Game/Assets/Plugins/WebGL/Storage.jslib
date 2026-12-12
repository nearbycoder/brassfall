mergeInto(LibraryManager.library, {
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
