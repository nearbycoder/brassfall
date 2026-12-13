"""Build Brassfall's stylized, nonfunctional game props. Run in Blender 5, in background."""
import bpy, math, os, struct, random
from mathutils import Vector, Euler, Matrix
from math import sin,cos,pi
root=os.path.dirname(os.path.abspath(__file__))
out=os.path.join(root,'../Game/Assets/Resources/Meshes')
os.makedirs(out,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ink='272827'; black='131716'; steel='545958'; metal='85877e'; ivory='d9d2bd'; rubber='242724'; gold='ca8927'; fire='fa4916'; ice='f4bb53'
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
 if sides:o['roundPart']=True
 for v in o.data.vertices:
  v.co.x*=d[0];v.co.y*=d[2];v.co.z*=d[1]
 o.location=(p[0],p[2],p[1])
 o.rotation_euler=Euler(tuple(math.radians(v) for v in (rot[0],rot[2],rot[1])))
 o.data.materials.append(mat(c))
 if b>=.003:
  # Keep a flat land between bevels even after world coordinates round to float32.
  m=o.modifiers.new('Chamfer','BEVEL');m.width=min(b,.4*min(d));m.segments=2 if b>=.006 else 1;m.affect='EDGES'
 objs.append((o,c))
def tube(z,y,diam,length,c,x=0,n=12,b=.004):
 piece((x,y,z),(diam,length,diam),c,b,(90,0,0),n)
def bolt(x,y,z,d=.014,c=metal):
 piece((x,y,z), (d,.007,d),c,0,(0,0,90),8)
def exhibit(o):
 # Arrange the editable originals in elevation, after writing the game geometry.
 # The large crown and the two round faces each need a wider berth.
 pos={
  'gun0':(-2.8,2.15),'gun1':(-1.45,2.15),'gun2':(.16,2.15),'grip':(1.62,2.15),
  'gun3':(-2.8,1.32),'gun4':(-1.18,1.32),'gun5':(.44,1.32),'support':(1.62,1.32),
  'tile':(2.99,1.9),'brace':(2.99,.9),
  'mark':(-2.51,-.35),'lock':(-.05,-.35),'cache':(2.42,-.35),
  'crown':(-1.74,-2.18),'fan':(1.14,-2.18),'salvage':(2.44,-2.18),'vendor':(4.60,-.13)
 }
 turn=Matrix.Identity(4)
 if o.name.startswith('gun') or o.name in ('grip','support'):
  turn=Matrix.Rotation(-pi/2,4,'Z')
 elif o.name=='fan':turn=Matrix.Rotation(pi/2,4,'X')
 elif o.name in ('tile','brace','mark','lock','crown'):
  turn=Matrix.Rotation(pi,4,'Z')
 m=turn@o.matrix_world
 center=sum((m@Vector(p) for p in o.bound_box),Vector())/8
 x,z=pos[o.name]
 o.matrix_world=Matrix.Translation(Vector((x,0,z))-center)@m
def export(name):
 global objs
 g=bpy.context.evaluated_depsgraph_get()
 verts=bytearray()
 for o,c in objs:
  obj=o.evaluated_get(g); mesh=obj.to_mesh(); mesh.calc_loop_triangles()
  trans=obj.matrix_world
  for tri in mesh.loop_triangles:
   if tri.normal.length_squared<.99:
    raise ValueError(f"{name} has a collapsed triangle on {o.name}")
   norm=trans.to_3x3()@tri.normal
   # Store bevel wear in vertex alpha. Large surfaces keep the base coat.
   # Do not mistake a radial wall for a bare metal bevel.
   components=sorted(abs(q) for q in tri.normal)
   edge=components[1]>.04 and (o.get('roundPart') is None or components[0]>.02 or abs(tri.normal.z)>.02)
   for idx in reversed(tri.vertices):
    p=trans@mesh.vertices[idx].co
    verts.extend(struct.pack('<6f',p.x,p.z,p.y,norm.x,norm.z,norm.y)+bytes.fromhex(c)+bytes([65 if edge else 255]))
  # Join the evaluated surfaces. Otherwise Blender reuses the first object's
  # bevel on every part, and the editable library disagrees with the game.
  if o.modifiers:
   original=o.data
   o.data=bpy.data.meshes.new_from_object(obj)
   o.modifiers.clear()
   if not original.users:bpy.data.meshes.remove(original)
  obj.to_mesh_clear()
 with open(os.path.join(out,name+'.bytes'),'wb') as f:f.write(verts)
 print(name,len(verts)//84,'triangles',flush=True)
 bpy.ops.object.select_all(action='DESELECT')
 for ob,_ in objs:ob.select_set(True)
 bpy.context.view_layer.objects.active=objs[0][0];bpy.ops.object.join()
 o=bpy.context.object;o.name=name;o.data.name=name
 exhibit(o)
 o.select_set(False)
 objs=[]
def relief(side,offset,outline,color,thickness=.006,bevel=0):
 # The artist draws an enamel applique in the side elevation (run, height).
 # Keep both faces readable when the exhibit turns on the inspection stand.
 points=list(outline)
 if sum(z*y1-y*z1 for (z,y),(z1,y1) in zip(points,points[1:]+points[:1]))*side<0:points.reverse()
 n=len(points)
 coords=[(side*x,z,y) for x in (offset,offset+thickness) for z,y in points]
 faces=[list(reversed(range(n))),list(range(n,n*2))]
 faces.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
 mesh=bpy.data.meshes.new("Enamel");mesh.from_pydata(coords,[],faces);mesh.update()
 o=bpy.data.objects.new("Enamel",mesh);bpy.context.collection.objects.link(o)
 o.data.materials.append(mat(color))
 if bevel:
  mod=o.modifiers.new('Rolled edge','BEVEL');mod.width=min(bevel,.4*thickness);mod.segments=2
 objs.append((o,color))

def medallion(side,x,y,z,d,c):
 for i,(f,color) in enumerate([(1,black),(.9,metal),(.79,c),(.57,ink),(.28,c)]):
  piece((side*(x+i*.004),y,z),(d*f,.005,d*f),color,0,(0,0,90),24)

def shell(k):
 base=['50554c','7d6348','565b41','695a45','666866','4c524d'][k]
 light=['777969','927e60','7a7957','8d7b58','929389','727869'][k]
 dark=['353832','544733','33382a','40382c','3b413f','29342f'][k]
 accent=['916249','a34521','ae692d','794937','9e9380','bf391c'][k]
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
   tube(z,.144,.127,.026,black);tube(z-.016,.144,.094,.009,'121f21');tube(z-.022,.144,.062,.007,'2c4444')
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
 # Individual weathered ID plates, inventory pips, chipped enamel and fabric wraps.
 for h in [-1,1]:
  side=(w*.5+.005)*h
  piece((side,-.07,.055),(.007,.048,.129),black,.002)
  for i in range(13):
   piece((side+.004*h,-.070,.005+i*.008),(.002,.024 if i%4 else .033,.002+i%3*.0015),ivory)
  for i in range(k+1):
   piece((h*(w*.5+.009),-.059,-.066+i*.012),(.005,.022,.005),light,.001,(14,0,0))
  for i in range(31):
   z=r.uniform(-.058,.21)
   piece((side,.044,z),(.003,r.uniform(.001,.008),r.uniform(.003,.013)),r.choice([metal,steel,dark]),0,(r.randrange(-32,32),0,0))
 if k in (1,2,3,4):
  for j in range(5):
   piece((0,-.014,-.318+j*.018),(w*.88,.153,.019),['433e30','645c46','534d3b'][j%3],.006,(j-3,2,0))
 if k in [2,4]:
  # The rib is thinner than the default bevel and would collapse along its rim.
  for j in range(8):tube((-.081 if k==4 else -.015)+j*.004,.144,.127,.0017,ink,b=0)
 if k==0:
  for j in range(6):piece((0,.057,.028+j*.022),(.055,.007,.009),steel,.001)
 if k==5:
  for j in range(3):
   piece((0,.084,.285+j*.056),(.11,.017,.039),dark,.004)
   piece((0,.094,.285+j*.056),(.06,.004,.012),accent)
 # Salvage yard identity plates, stamped bars and nicked orange enamel.
 badge=['e69c42','56a9a4','cdbc96','ce572c','76a9c0','c83218'][k]
 for sign in (-1,1):
  x=sign*(w*.5+.011)
  piece((x,-.022,.128),(.012,.069,.106),'242321',.003)
  for j in range(k+1):
   piece((x+sign*.008,-.017,.09+j*.014),(.005,.039,.008),badge,.001,(16,0,0))
  for i in range(2):
   piece((x,.004,length*(.47+i*.13)),(.013,.067,.022),badge,.002,(-17,0,0))
  for j in range(3):
   piece((sign*(w*.5+.003),.051,.049+j*.024),(.011,.013,.021),steel,.002,(-5,j*3,0))
  for j in range(5):
   piece((sign*(w*.5+.002),-.043,-.028+j*.011),(.009,.087,.0045),'423f35',.001,(-9,0,0))
 if k in (1,3,5):
  for j in range(3):
   piece((0,.082,.178+.026*j),(w*1.09,.026,.014),[black,badge,metal][j],.003,(0,0,0))
 if k==0:
  # Rook — ochre foundry enamel, castle stamp and a checkered spine.
  for h in [-1,1]:
   relief(h,.051,[(-.081,.034),(-.064,.055),(.224,.055),(.288,.032),(.267,-.015),(.161,-.015),(.135,.007),(-.081,.007)],'d89531',.013,.003)
   relief(h,.065,[(-.058,.01),(.046,.01),(.014,.053),(-.058,.053)],'282722')
   for j in range(3):
    piece((h*.073,.042,-.04+j*.017),(.004,.016,.012),ivory)
   relief(h,.071,[(-.044,.035),(.002,.035),(-.002,.017),(-.04,.017)],ivory,.003)
   relief(h,.047,[(-.052,-.149),(.033,-.136),(-.012,-.267),(-.068,-.28)],'785037',.011,.003)
   for j in range(3):
    piece((h*.06,-.179-j*.032,-.016-j*.007),(.006,.012,.047),'342c23',.001,(-14,0,0))
  for i in range(4):
   for j in (-1,1):piece((j*.016,.062,.018+i*.024),(.03,.004,.023),[ink,'e6b363'][(i+(j+1)//2)%2])
  piece((0,.032,-.094),(.088,.023,.008),gold,.003)
 if k==1:
  # Jackal — a forked turquoise mask with a pair of ivory fangs.
  for h in [-1,1]:
   relief(h,.062,[(.16,.04),(.303,.079),(.414,.05),(.36,-.061),(.271,-.056),(.192,-.012)],'327c77',.019,.005)
   relief(h,.081,[(.18,.042),(.296,.067),(.406,.048),(.297,.026)],'87c8b7')
   relief(h,.083,[(.225,.005),(.378,.032),(.343,-.039),(.296,-.041)],'162625')
   for j in range(2):
    z=.27+j*.049
    relief(h,.09,[(z,.005+j*.009),(z+.037,.01+j*.009),(z+.032,-.033+j*.009)],ivory,.003)
   relief(h,.052,[(-.402,.052),(-.346,.061),(-.165,.021),(-.126,-.062),(-.231,-.049),(-.404,-.098)],'3a5550',.013,.004)
   for j in range(3):piece((h*.071,-.012,-.29+j*.027),(.012,.065,.012),'74aea1',0,(-20,0,0))
  for j in range(2):piece((0,.073,.135+j*.029),(.114,.014,.017),'66b7a6',.003)
 if k==2:
  # Harrier — swept olive fairing under a set of ivory, flame-tipped feathers.
  for h in [-1,1]:
   relief(h,.06,[(.166,-.012),(.244,.043),(.55,.059),(.562,-.015),(.454,-.076),(.265,-.09)],'454d33',.015,.004)
   for j in range(3):
    z=.225+j*.078
    relief(h,.075,[(z,-.063),(z+.059,.037),(z+.174,.045),(z+.1,.008),(z+.045,-.061)],['ded8ae','bdb78e','e88736'][j],.007,.002)
    piece((.084*h,-.044,z+.056),(.004,.011,.02),black)
   relief(h,.064,[(-.381,.055),(-.232,.07),(-.091,.026),(-.126,-.023),(-.277,-.016),(-.41,-.051)],'77754b',.009,.003)
   for j in range(3):
    piece((h*.075,.015,-.287+j*.024),(.007,.074,.014),ivory,0,(-20,0,0))
   medallion(h,.078,-.012,.111,.076,'eda556')
  tube(-.052,.144,.069,.003,'296265',0,24,0)
  tube(-.055,.162,.013,.004,'c3f1e8',-.014,12,0)
 if k==3:
  # Mammoth — furnace red slab, oversized mill seal and tusk inlay.
  for h in (-1,1):
   relief(h,.077,[(.18,.043),(.36,.094),(.591,.079),(.655,.026),(.596,-.122),(.394,-.14),(.187,-.049)],'973918',.036,.008)
   relief(h,.114,[(.268,.03),(.362,.077),(.597,.054),(.572,-.016),(.396,-.023)],'da622d',.007,.002)
   relief(h,.121,[(.351,-.029),(.54,-.036),(.615,-.001),(.549,-.088),(.455,-.106)],'e6c599')
   for j in range(4):
    piece((h*.126,.024,.387+.049*j),(.011,.049,.024),black,.003,(-23,0,0))
   medallion(h,.117,-.019,.282,.136,'e6ac4a')
   relief(h,.074,[(-.414,.035),(-.205,.066),(-.165,-.023),(-.398,-.119)],'703521',.019,.004)
  medallion(-1,.207,-.203,.157,.183,'e89b39')
  for j in range(4):piece((0,.092,.319+j*.047),(.216,.025,.017),'82452c',.005)
 if k==4:
  # Osprey — a long ice-blue keel with a pale hooked beak and a star field.
  for h in (-1,1):
   relief(h,.057,[(.152,.007),(.27,.032),(.642,.046),(.779,-.009),(.425,-.092),(.25,-.062)],'39526a',.019,.004)
   relief(h,.076,[(.239,-.035),(.612,.036),(.736,-.002),(.545,-.007),(.24,-.052)],'84bfca',.007)
   relief(h,.084,[(.523,.014),(.633,.033),(.766,-.009),(.722,-.042),(.732,-.015),(.619,.006)],ivory,.003)
   relief(h,.055,[(-.419,.051),(-.282,.101),(-.087,.034),(-.152,-.047),(-.407,-.108)],'435363',.016,.005)
   for j in range(3):
    relief(h,.072,[(-.396,.043-j*.033),(-.246,.066-j*.033),(-.354,.017-j*.033)],['8ac6d7',ivory,'7695a0'][j],.005)
   for j in range(6):bolt(h*.084,.016-j*.008,.259+j*.068,.009,ivory)
  for z in [-.079,.192,.233]:tube(z,.144,.129,.009,'91bace',0,32,.001)
  for j,c in enumerate(['225c75','458497','97e3ec']):
   tube(-.129-j*.003,.144+j*.011,.079/(1+j),.004,c,-j*.009,24,0)
 if k==5:
  # Atlas — dark cast flywheel casing with radially indexed copper ribs.
  for h in [-1,1]:
   relief(h,.097,[(-.12,.015),(.024,.101),(.266,.092),(.418,.054),(.47,-.062),(.339,-.136),(.116,-.123),(-.128,-.044)],'353d40',.035,.005)
   relief(h,.132,[(-.082,.017),(.071,.078),(.324,.061),(.396,.008),(.104,.026)],'be4023',.009)
   medallion(h,.138,-.015,.19,.217,'ea6629')
   for j in range(12):
    angle=j*pi/6
    piece((h*.154,.083*cos(angle)-.015,.19+.083*sin(angle)),(.012,.035,.009),gold,0,(j*30,0,0))
   for j in range(4):piece((h*.139,-.04,.314+j*.032),(.016,.094,.017),black,.004,(-16,0,0))
   relief(h,.076,[(-.408,.058),(-.176,.064),(-.092,.006),(-.226,-.071),(-.386,-.106)],'642f23',.028,.007)
  for j in [-1,1]:
   piece((j*.061,.118,.174),(.055,.051,.194),ink,.008)
   for i in range(4):piece((j*.061,.146,.12+i*.035),(.039,.009,.019),'da4019')
 export('gun'+str(k))
for k in range(6):shell(k)
# Sleeves, cuffs, gloves and knuckle pads
for left in [False,True]:
 side=-1 if left else 1
 piece((side*.114,-.243,-.21),(.162,.177,.49),'494b39',.044,(23,side*23,0))
 for i in range(3):piece((side*(.082+i*.026),-.209-i*.025,-.129-i*.06),(.184,.18,.07),['374535','707249','404d36'][i],.019,(23,side*23,0))
 piece((side*.057,-.18,-.073),(.159,.157,.106),rubber,.021,(23,side*23,0))
 piece((side*.048,-.119,-.004),(.143,.15,.146),'322e2a',.023)
 for i in range(4):
  piece((0,-.178+i*.032,.055),(.152,.04,.066),'493f32',.011)
  piece((side*.073,-.174+i*.032,.044),(.032,.033,.058),'665743',.008)
 piece((side*.078,-.068,-.001),(.053,.062,.132),'524432',.017,(17,0,0))
 # Stitched canvas cuff and reinforced knuckle ridges
 for row in range(4):
  for st in range(5):
   piece((side*.092,-.187+row*.032,.025+st*.007),(.003,.004,.004),'998870')
 for a in range(6):
  piece((side*.123,-.218+a*.013,-.11+a*.008),(.018,.006,.05),'24261d',.002,(23,side*23,0))
 # Palm folds, padded knuckles and double-stitched cloth wrist patch.
 for i in range(4):
  y=-.177+i*.032
  piece((side*.09,y,.041),(.019,.028,.045),'342d25',.007,(-6,0,0))
  piece((side*.099,y,.043),(.006,.017,.031),'b28b54' if i==3 else '876e4e',.003)
  for j in (-1,1):
   piece((side*.073,y+.012,.044+j*.016),(.019,.004,.005),'c6ad81')
 for i in [-1,1]:
  piece((side*.115,-.182+i*.025,-.13+i*.019),(.123,.009,.056),'272e25',.004,(23,side*23,0))
 piece((side*.112,-.124,-.15),(.112,.025,.092),'1d231e',.01,(23,side*23,0))
 for i in range(3):
  piece((side*.11+(i-1)*.022,-.109,-.16+(i-1)*.009),(.012,.006,.065),'68b8a8' if left else 'e3a148',.001,(23,side*23,0))
 for i in range(9):
  piece((side*.096,-.085-i*.011,-.047),(.014,.005,.009),'b8a377',.001)
 export('support' if left else 'grip')
# Laminated, recessed steel slabs. The shader assigns a continuous stencil across all slabs.
piece((0,0,.048),(.997,.997,.25),'202525',.029)
piece((0,0,-.094),(.982,.982,.128),'535652',.024)
piece((0,0,-.146),(.956,.956,.070),'656964',.015)
for i in [-1,1]:
 for j in [-1,1]:
  tube(-.183,i*.402,.057,.009,'212421',j*.402,10,.001)
  tube(-.19,i*.402,.031,.009,'7e8077',j*.402,6,.001)
for i in [-1,1]:piece((i*.32,.005,-.181),(.007,.067,.002),'343932')
for sign in [-1,1]:
 for j in range(4):
  piece((sign*(.36-.024*j),-.31,-.182),(.01,.063,.003),ink,.001,(0,0,-26))
 for j in range(6):
  piece(((j-2.5)*.11,sign*.464,-.178),(.077,.021,.012),'40382d',.002)
# A low-profile pressed frame with dark vent pockets on the laminated plates.
for sign in [-1,1]:
 for h in [-1,1]:
  piece((sign*.341,h*.343,-.184),(.156,.021,.009),'222626',0,(0,0,sign*h*45))
  piece((sign*.339,h*.342,-.191),(.114,.009,.008),'99805b',0,(0,0,sign*h*45))
 piece((sign*.446,0,-.182),(.056,.49,.007),'212422')
 for j in range(5):
  piece((sign*.446,.19-j*.095,-.19),(.035,.054,.014),'866343' if j==2 else '444848',0,(0,0,sign*15))
 piece((0,sign*.423,-.184),(.32,.018,.006),'2f3433')
export('tile')
# Reinforced corners with a pair of warning lamps.
for s in range(2):
 p=(.24,.072,-.03) if s==0 else (.072,.24,-.03)
 d=(.52,.17,.176) if s==0 else (.17,.52,.176)
 piece(p,d,ink,.018)
 piece((p[0],p[1],-.122),(d[0]-.025,d[1]-.025,.034),'6c695c',.009)
for x,y in [(.068,.068),(.436,.073),(.073,.436)]:
 tube(-.14,y,.061,.027,black,x,10)
 tube(-.156,y,.038,.018,steel,x,6)
piece((.239,.074,-.143),(.222,.064,.02),black,.003)
for i in range(3):piece((.174+i*.064,.074,-.157),(.055,.026,.01),fire)
for j in range(4):
 piece((.066,.162+j*.062,-.151),(.081,.029,.018),gold if j%2 else black,0,(0,0,-24))
piece((.14,.14,-.141),(.118,.118,.029),'805332',.006,(0,0,45))
tube(-.165,.14,.082,.039,black,.14,8,.002)
tube(-.191,.14,.056,.021,metal,.14,6,.001)
export('brace')
# One continuous crown casting per Citadel face with a lit kiln behind its teeth.
piece((0,0,0),(3.64,.52,.93),'292b2a',.06)
piece((0,0,-.468),(3.48,.31,.063),'e54515',.016)
piece((0,0,-.504),(3.38,.058,.01),'ffba4e')
for j in range(-5,6):
 tooth=.54+.06*(5-abs(j))+.11*(j%2)
 piece((j*.286,.023,-.52),(.146,tooth,.145),'756048',.017,(0,0,17))
 piece((j*.286-.065,tooth*.46,-.527),(.192,.082,.223),'ac8f66',.018,(0,0,17))
for side in [-1,1]:
 piece((side*1.692,.098,-.29),(.315,.79,.57),'343838',.037)
 for y in [-.087,.045,.177,.309]:
  piece((side*1.692,y,-.59),(.184,.067,.059),'ff7a1b',.009)
tube(-.61,.006,.64,.15,ink,0,12,.016)
tube(-.692,.006,.53,.04,gold,0,12,.003)
tube(-.722,.006,.431,.025,black,0,12,.003)
for z in [-1,0,1]:piece((z*.099,.011,-.741),(.051,.214,.029),'ffba4e',.004,(0,0,-21))
export('crown')
# Segmented kiln iris with a ceramic center, shrouded lamps and lobed outer rim.
for i,(d,c) in enumerate([(2.01,black),(1.94,'82755d'),(1.86,'191715'),(1.47,'471c11'),(1.32,'ff460b'),(1.12,'ff8c15'),(.93,'251c13'),(.72,'ff4810'),(.39,'fff3bc')]):
 tube(-.014*i,0,d,.024,c,0,48,.002)
for j in range(16):
 a=j*pi/8
 def lug(radius,z,dx,dy,dz,color):
  piece((radius*sin(a),radius*cos(a),z),(dx,dy,dz),color,.004,(0,0,math.degrees(a)))
 lug(.846,-.054,.26,.221,.057,'534939' if j%2 else '352f29')
 lug(.799,-.088,.22,.07,.022,'ff6520' if j%4 else 'ffeac4')
 if j%4==0:
  lug(.97,-.084,.108,.289,.054,black)
  lug(.974,-.122,.055,.24,.020,ivory)
 if j%2:tube(-.09,.89*cos(a),.055,.02,metal,.89*sin(a),8,.001)
# Ceramic vanes make the turning iris legible at a distance.
for j in range(8):
 a=j*pi/4
 lug(.535,-.127,.132,.142,.027,'461d13')
 lug(.56,-.147,.063,.107,.016,'ffc865')
 if j%2==0:lug(.739,-.13,.028,.341,.025,ivory)
tube(-.139,0,.377,.057,'fff4be',0,24,0)
export('mark')
# Interlocks use a quiet center for the numeral and a separate diamond housing.
for size,z,c in [(1.47,0,black),(1.39,-.035,gold),(1.245,-.069,ink),(1.08,-.105,'272725')]:
 piece((0,0,z),(size,size,.065),c,.026,(0,0,45))
for j in range(4):
 a=j*pi/2
 lug(.814,-.131,.235,.162,.064,'fd8c23')
 lug(.815,-.172,.112,.092,.032,'fff1bd')
tube(-.155,0,1.09,.04,black,0,32,0)
export('lock')
piece((0,0,0),(1.29,.805,.83),'705134',.07)
for i in [-1,1]:
 piece((i*.454,0,0),(.139,.94,.941),ink,.025)
 for j in range(5):
  piece((i*.456,-.26+j*.131,-.48),(.10,.055,.022),'fabc4e',.006,(0,0,-21))
 piece((i*.705,0,0),(.51,.165,.30),steel,.02)
 piece((i*.929,.092,0),(.581,.163,.581),black,.019,(0,0,0),18)
 piece((i*.929,.17,0),(.463,.04,.463),metal,.004,(0,0,0),18)
 piece((i*.929,.19,0),(.357,.042,.357),ink,.003,(0,0,0),18)
 piece((i*.929,.212,0),(.175,.051,.175),gold,.012,(0,0,0),12)
 for z in [-.24,.24]:piece((i*.929,-.02,z),(.185,.074,.059),fire,.012)
for y in [-.34,.34]:
 piece((0,y,-.425),(.821,.116,.084),gold,.012)
 for i in range(7):piece((-.29+i*.096,y,-.47),(.045,.092,.02),black,.002,(0,0,-25))
piece((0,0,-.45),(.57,.55,.044),ink,.015)
for a in [0,90]:piece((0,0,-.49),(.134,.39,.046),'fff4c2',.005,(0,0,a))
# Split amber skids and protective circular cheeks on the supply carrier.
for h in (-1,1):
 for z in (-.3,.29):
  piece((h*.46,-.493,z),(.177,.163,.122),steel,.018,(0,0,h*15))
 piece((h*.482,-.581,0),(.198,.08,.879),black,.024)
 piece((h*.482,-.615,-.08),(.171,.044,.51),gold,.01)
 for j in [-1,1]:
  piece((h*.268,.092*j,-.468),(.05,.087,.038),'a4f8ea',.008)
 piece((h*.929,.23,0),(.523,.038,.531),'5e5541',.003,(0,0,0),20)
piece((0,.484,0),(.401,.149,.212),ink,.027)
piece((0,.55,0),(.306,.054,.129),'ffd065',.008)
export('cache')
for j in range(3):
 a=2*pi*j/3
 piece((.146*sin(a),0,.146*cos(a)),(.068,.038,.282),'999d94',.009,(0,-j*120,0))
 piece((.246*sin(a),0,.246*cos(a)),(.077,.045,.054),'fdac34',.006,(0,-j*120,0))
piece((0,0,0),(.146,.073,.146),ink,.009,(0,0,0),14)
export('fan')
# Salvage has its own modeled silhouette. Lit strips remain separate in the player.
for y,d,h,c in [(0,.55,.634,'247261'),(.314,.636,.092,black),(-.314,.636,.092,black),(.379,.455,.051,steel),(.42,.239,.041,ink)]:
 piece((0,y,0),(d,h,d),c,.012,(0,0,0),16)
for j in range(8):
 a=pi*j/4
 def radial(r,y,w,h,depth,col):
  piece((r*sin(a),y,r*cos(a)),(w,h,depth),col,.005,(0,-j*45,0))
 radial(.288,0,.052,.668,.058,ink if j%2 else gold)
 for s in [-1,1]:
  radial(.309,s*.309,.087,.084,.032,'a38d65')
  radial(.33,s*.31,.043,.042,.021,black)
for h in [-1,1]:
 piece((h*.153,.44,0),(.048,.175,.055),gold,.007)
 piece((h*.155,.495,0),(.051,.095,.055),steel,.007,(0,0,36*h))
piece((0,.535,0),(.303,.04,.068),ivory,.008)
export('salvage')
# Retrofit booth. Broad worn corners, a recessed three-window carousel,
# mechanical ticket box and a raised enamel marquee. The glass, lamps and
# current stock labels are separate animated surfaces in the player.
rust='9b3520'; orange='e45728'; bottle='246958'; enamel='eddda9'
def cabinet(x,y,z,w,h,d,col,b=.009,angle=0):
 piece((x,y,z),(w,h,d),col,b,(0,0,angle))
cabinet(0,1.27,.02,1.64,2.42,.91,rust,.075)
cabinet(0,.117,.0,1.8,.19,1.084,black,.03)
cabinet(0,.27,0,1.73,.134,1,steel,.017)
cabinet(0,2.44,0,1.81,.144,1.038,steel,.03)
cabinet(0,1.455,-.452,1.574,1.76,.18,black,.039)
cabinet(0,1.52,-.54,1.377,1.44,.038,'151d1c')
for s in (-1,1):
 cabinet(s*.791,1.356,-.47,.15,2.131,.23,orange,.041)
 cabinet(s*.811,1.343,.372,.102,2.217,.143,ink,.014)
 cabinet(s*.82,1.42,-.055,.067,1.38,.63,'be4826',.021)
 cabinet(s*.856,1.34,-.03,.016,.79,.45,ink,.004)
 for j in range(8):
  cabinet(s*.873,1.052+j*.085,-.03,.039,.031,.394,steel,0)
 for j in [.4,1.04,2.21]:
  cabinet(s*.788,j,-.473,.186,.082,.273,ink,.009)
  tube(-.616,j,.048,.022,metal,s*.788,8,.002)
 cabinet(s*.766,2.542,-.19,.086,.415,.184,ink)
 cabinet(s*.777,2.695,-.341,.084,.122,.21,gold)
# Raised marquee with ribbed end caps.
cabinet(0,2.713,-.23,1.798,.452,.394,black,.047)
cabinet(0,2.713,-.432,1.718,.382,.086,enamel,.023)
cabinet(0,2.713,-.482,1.664,.344,.029,'212620',.012)
for s in (-1,1):
 for j in range(4):
  cabinet(.86*s,2.596+.067*j,-.262,.133,.027,.344,metal,.004)
for j in range(3):
 y=2.011-j*.39
 cabinet(0,y,-.557,1.352,.357,.092,steel,.018)
 cabinet(0,y,-.606,1.288,.314,.034,black,.008)
 cabinet(-.477,y,-.637,.281,.273,.04,bottle,.012)
 cabinet(.523,y,-.627,.111,.234,.048,orange,.005)
 tube(-.666,y+.025,.092,.056,black,.523,12,.003)
 for s in [-1,1]:
  tube(-.627,y-.123,.027,.014,metal,s*.607,8,0)
# Coin return, pull handle and lower vents.
cabinet(0,.854,-.543,1.415,.285,.19,'b14221',.03)
cabinet(-.153,.84,-.652,.963,.175,.061,ink)
cabinet(-.187,.863,-.685,.756,.047,.023,black)
cabinet(-.187,.805,-.706,.756,.019,.101,metal,.007)
cabinet(.468,.852,-.671,.315,.192,.084,gold)
tube(-.762,.852,.135,.147,steel,.468,14,.009)
cabinet(.452,.848,-.843,.171,.054,.061,ivory,.012,23)
cabinet(0,.496,-.513,1.376,.314,.11,ink)
for j in range(11):
 cabinet(-.583+j*.119,.493,-.578,.058,.192,.03,steel,.003,-21)
# Caged beacon and the insulated rear conduit.
piece((.672,2.996,-.2),(.214,.135,.214),ink,.007,(0,0,0),12)
piece((.672,3.236,-.2),(.219,.042,.219),metal,.005,(0,0,0),12)
for j in range(6):
 a=pi*j/3
 cabinet(.672+.103*sin(a),3.158,-.2+.103*cos(a),.013,.163,.013,ink,0)
cabinet(0,1.334,.49,1.28,1.712,.105,steel,.032)
for j in range(4):
 cabinet(-.42+j*.28,1.302,.561,.053,1.375,.052,black,.004)
for y in (.718,1.862):
 cabinet(0,y,.606,1.072,.079,.061,rust,.005)
export('vendor')
# Show an uncluttered front elevation when opening the source library.
bpy.ops.object.select_all(action='DESELECT')
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  space=area.spaces.active
  space.shading.color_type='MATERIAL'
  space.overlay.show_floor=False
  space.region_3d.view_distance=8.2
  space.region_3d.view_location=(1,0,-.1)
  space.region_3d.view_rotation=Euler((pi/2,0,0)).to_quaternion()
  space.region_3d.view_perspective='ORTHO'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'Brassfall.blend'),compress=True)
import runpy
runpy.run_path(os.path.join(root,'surface.py'))['bake'](os.path.join(root,'../Game/Assets/Resources'))
