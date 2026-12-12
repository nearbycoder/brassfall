"""Build Brassfall's stylized, nonfunctional game props. Run in Blender 5, in background."""
import bpy, math, os, struct, random
from mathutils import Vector, Euler
from math import sin,cos,pi
root=os.path.dirname(os.path.abspath(__file__))
out=os.path.join(root,'../Game/Assets/Resources/Meshes')
os.makedirs(out,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ink='172130'; black='0d1621'; steel='475768'; metal='8797a0'; ivory='f3efda'; rubber='243140'; gold='ffb720'; fire='ff581e'; ice='4effec'
r=random.Random(192)
mats={}
def mat(c):
 if c not in mats:
  m=bpy.data.materials.new(c)
  m.diffuse_color=tuple((x/255)**2.2 for x in bytes.fromhex(c))+(1,)
  mats[c]=m
 return mats[c]
objs=[]
def piece(p,d,c,b=0,rot=(0,0,0),sides=None):
 if sides:
  bpy.ops.mesh.primitive_cylinder_add(vertices=sides,radius=.5,depth=1)
 else:bpy.ops.mesh.primitive_cube_add(size=1)
 o=bpy.context.object
 for v in o.data.vertices:
  v.co.x*=d[0];v.co.y*=d[2];v.co.z*=d[1]
 o.location=(p[0],p[2],p[1])
 o.rotation_euler=Euler(tuple(math.radians(v) for v in (rot[0],rot[2],rot[1])))
 o.data.materials.append(mat(c))
 if b:
  m=o.modifiers.new('Chamfer','BEVEL');m.width=b;m.segments=1;m.affect='EDGES'
 objs.append((o,c))
def tube(z,y,diam,length,c,x=0,n=12,b=.004):
 piece((x,y,z),(diam,length,diam),c,b,(90,0,0),n)
def bolt(x,y,z,d=.014,c=metal):
 piece((x,y,z), (d,.007,d),c,0,(0,0,90),8)
def export(name):
 global objs
 g=bpy.context.evaluated_depsgraph_get()
 verts=bytearray()
 for o,c in objs:
  obj=o.evaluated_get(g); mesh=obj.to_mesh(); mesh.calc_loop_triangles()
  trans=obj.matrix_world
  for tri in mesh.loop_triangles:
   norm=trans.to_3x3()@tri.normal
   for idx in reversed(tri.vertices):
    p=trans@mesh.vertices[idx].co
    verts.extend(struct.pack('<6f',p.x,p.z,p.y,norm.x,norm.z,norm.y)+bytes.fromhex(c)+b'\xff')
  obj.to_mesh_clear()
 with open(os.path.join(out,name+'.bytes'),'wb') as f:f.write(verts)
 print(name,len(verts)//84,'triangles',flush=True)
 bpy.ops.object.select_all(action='DESELECT')
 for ob,_ in objs:ob.select_set(True)
 bpy.context.view_layer.objects.active=objs[0][0];bpy.ops.object.join()
 o=bpy.context.object;o.name=name;o.location.x+=len(bpy.context.scene.objects)*2.6
 o.select_set(False)
 objs=[]
def shell(k):
 base=['677459','b38c57','657452','a08452','8e9c9e','486458'][k]
 light=['9aa475','d7b77b','909a68','ceae75','c6d4d6','769484'][k]
 dark=['454f3d','785939','364838','685637','506571','2e453f'][k]
 accent=[gold,fire,gold,'ff892a','47e6ff','ff5534'][k]
 length=[.33,.53,.70,.77,.93,.76][k]
 w=[.105,.135,.132,.18,.128,.205][k]
 # Layered silhouette and inset panels. All dimensions are arbitrary art units.
 piece((0,-.04,.075),(w,.136,.32),base,.021)
 piece((0,-.014,.078),(w+.009,.061,.335),ink,.012)
 piece((0,.028,.078),(w-.003,.052,.34),base,.013)
 piece((0,-.19,.004),(.092,.24,.111),rubber,.014,(-13,0,0))
 piece((0,-.30,-.021),(.106,.04,.13),black,.008)
 for i in range(4):
  piece((0,-.155-.033*i,.01-.007*i),(.098,.012,.114),ink,.003,(-13,0,0))
 piece((0,-.101,.102),(.046,.085,.136),black,.014)
 piece((0,-.101,.102),(.048,.053,.095),steel,.009)
 for sign in [-1,1]:
  x=(w/2+.004)*sign
  piece((x,.02,.003),(.008,.05,.125),dark,.002)
  for j in range(5): piece((x*1.06,.02,-.041+j*.021),(.006,.041,.01),ink,.001,(-16,0,0))
  for z in [-.046,.09,.20]:bolt(x,-.061,z,.017,ink)
  for j in range(3):piece((x,-.061,.136+.019*j),(.008,.027,.012),accent,.001,(-23,0,0))
  piece((x,-.011,.146),(.012,.026,.117),steel,.003)
  piece((x*1.05,-.011,.159),(.012,.012,.07),black,.002)
 piece((0,.003,-.092),(w*.82,.066,.018),steel,.005)
 piece((0,.002,-.102),(w*.62,.045,.01),ink,.002)
 for j in [-1,0,1]:piece((j*.017,.002,-.108),(.01,.009,.003),accent)
 if k==0:
  piece((0,.008,.261),(.109,.09,.106),ink,.009)
  piece((0,.001,.25),(.112,.038,.039),accent,.003)
  tube(.311,.014,.067,.045,steel);tube(.337,.014,.05,.013,black)
  piece((0,.067,.191),(.016,.031,.022),black,.002)
  piece((0,.071,.177),(.008,.013,.008),ice)
 else:
  piece((0,-.02,-.227),(w*.74,.096,.31),ink,.012)
  piece((0,-.016,-.325),(w*.85,.13,.224),dark,.021)
  piece((0,-.049,-.409),(w*.92,.215,.052),rubber,.01,(-9,0,0))
  piece((0,.04,-.28),(w*.75,.039,.192),base,.009)
  piece((0,-.16,.178),(.101,.192,.137),rubber,.01,(12,0,0))
  if k==3 or k==5:
   piece((-.045,-.204,.16),(.286,.20,.23),dark,.024)
   for i in range(6):piece((-.192,-.214,.08+.029*i),(.016,.151,.015),base,.002)
   for i in range(7):piece((-.115+i*.018,-.062,.117),(.015,.028,.107),gold,.004)
  else:
   for j in range(3):piece((-.051,-.174,.138+.028*j),(.01,.141,.012),steel,.002,(12,0,0))
   piece((0,-.262,.202),(.117,.024,.15),black,.003,(12,0,0))
  end=length-(.27 if k==4 else .15)
  piece((0,-.019,(end+.21)/2),(w*.89,.129,end-.21),base,.019)
  for i in range(int((end-.21)/.036)):
   for sign in (-1,1):
    x=w*.45*sign
    piece((x,.004,.237+i*.036),(.008,.031,.023),black,.003,(-18,0,0))
    piece((x,-.052,.237+i*.036),(.013,.028,.025),dark,.002)
  if k==5:
   for j in range(6):tube(.625,.067*cos(j*pi/3),.048,.349,steel,.067*sin(j*pi/3))
   for z in [.5,.712,.775]:tube(z,0,.212,.047,ink);tube(z+.008,0,.217,.012,accent)
  else:
   tube(length-.09,0,.065,.24,ink)
   tube(end-.015,0,w*1.05,.046,dark)
   tube(length-.061,0,.081,.038,accent)
   tube(length,0,.086 if k!=4 else .104,.105,steel)
   for j in range(3):tube(length-.035+.032*j,0,.093 if k!=4 else .109,.016,ink)
   tube(length+.053,0,.052,.008,black)
  # Painted fragments over the side plates.
  for j in range(26):
   z=r.uniform(-.056,.218); y=r.choice([-.084,-.071,.036])
   piece((-w*.5,y,z),(.005,.01,r.uniform(.012,.039)),r.choice([dark,base,light]))
  for j in range(int((end+.05)/.026)):
   piece((0,.064,-.043+j*.026),(w*.60,.021,.017),ink,.002)
  if k in (2,3,4):
   piece((0,.093,.083),(.077,.044,.196),black,.005)
   tube(.075,.144,.104,.304 if k==4 else .17,ink)
   for z in ([-.083,-.057,.164,.236] if k==4 else [-.012,.019,.134,.168]):
    tube(z,.144,.124,.028,steel)
   z=-.10 if k==4 else -.03
   tube(z,.144,.127,.026,black);tube(z-.016,.144,.094,.009,'205461');tube(z-.022,.144,.062,.007,'298795')
   tube(z-.027,.161,.018,.006,ice,-.016)
   tube(.11,.144,.113,.017,accent)
   piece((0,.21,.047),(.049,.036,.049),black,.005,(0,0,0),10)
  elif k==1:
   for x in [-.043,.043]:piece((x,.11,.052),(.018,.091,.057),rubber,.003)
   piece((0,.153,.052),(.092,.017,.057),rubber,.003)
   piece((0,.108,.05),(.008,.008,.009),fire)
 if k in (0,5):
  for x in [-.03,.03]:
   piece((x,.065,-.039),(.025,.033,.038),black,.004)
   piece((x,.065,-.059),(.012,.009,.004),ice)
 export('gun'+str(k))
for k in range(6):shell(k)
# Sleeves, cuffs, gloves and knuckle pads
for left in [False,True]:
 side=-1 if left else 1
 piece((side*.114,-.243,-.21),(.162,.177,.49),'545d41',.044,(23,side*23,0))
 for i in range(3):piece((side*(.082+i*.026),-.209-i*.025,-.129-i*.06),(.184,.18,.07),['374535','707249','404d36'][i],.019,(23,side*23,0))
 piece((side*.057,-.18,-.073),(.159,.157,.106),rubber,.021,(23,side*23,0))
 piece((side*.048,-.119,-.004),(.143,.15,.146),'322e2a',.023)
 for i in range(4):
  piece((0,-.178+i*.032,.055),(.152,.04,.066),'493f32',.011)
  piece((side*.073,-.174+i*.032,.044),(.032,.033,.058),'766145',.008)
 piece((side*.078,-.068,-.001),(.053,.062,.132),'524432',.017,(17,0,0))
 export('support' if left else 'grip')
# A single impact tile, duplicated into independently animated armour.
piece((0,0,.035),(.99,.99,.29),ink,.065)
piece((0,0,-.108),(.965,.965,.16),'627480',.053)
piece((0,0,-.187),(.845,.861,.042),'a8b5bc',.033)
piece((0,0,-.208),(.76,.75,.009),'8596a4',.003)
for i in [-1,1]:
 for j in [-1,1]:
  tube(-.21,i*.366,.061,.018,ink,j*.366,8)
  tube(-.221,i*.366,.026,.007,metal,j*.366,6)
piece((0,.433,-.195),(.287,.026,.011),gold)
for j in range(3):piece((-.24+j*.063,-.279,-.217),(.038,.10,.008),ivory,0,(0,0,22))
export('tile')
# Front of an active bullseye.
for i,(d,c) in enumerate([(1.98,ink),(1.83,ivory),(1.67,fire),(1.25,ivory),(.93,'f94319'),(.51,'ff9922'),(.29,'fff9cd')]):tube(-.012*i,0,d,.021,c,0,48,.005)
export('mark')
piece((0,0,0),(1.33,.89,.91),gold,.08)
for i in [-1,1]:
 piece((i*.49,0,0),(.137,.99,.97),ink,.028)
 piece((i*.67,0,0),(.4,.126,.41),steel,.02)
 piece((i*.82,.11,0),(.32,.22,.34),ink,.02,(0,0,0),12)
 piece((i*.82,.24,0),(.74,.042,.11),ivory,.009)
piece((0,0,-.47),(.55,.55,.03),ink,.015)
for a in [0,90]:piece((0,0,-.496),(.13,.37,.02),ice,0,(0,0,a))
export('cache')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'Brassfall.blend'),compress=True)
