"""Writes the .shadergraph files. All logic is in Assets/Shaders/*.hlsl; a graph is one function node plus settings.
Run: python tools/shaders/make_graphs.py"""
import json, hashlib, os
OUT = 'Assets/Shaders'
SG, HD = 'UnityEditor.ShaderGraph.', 'UnityEditor.Rendering.HighDefinition.ShaderGraph.'

class Graph:
    def __init__(self, name): self.name, self.objs, self.n, self.nodes, self.edges, self.props = name, [], 0, [], [], []
    def id(self):
        self.n += 1; return hashlib.md5(f'{self.name}{self.n}'.encode()).hexdigest()
    def obj(self, type, ver=0, **k):
        o = {'m_SGVersion': ver, 'm_Type': type, 'm_ObjectId': self.id(), **k}; self.objs.append(o); return o
    def slot(self, dim, idx, name, out, stage=3, kind=None, value=0.0):
        base = dict(m_Id=idx, m_DisplayName=name, m_SlotType=1 if out else 0, m_Hidden=False, m_ShaderOutputName=name.replace(' ', ''), m_StageCapability=stage)
        if dim == 1: base.update(m_Value=value, m_DefaultValue=value, m_Labels=[], m_LiteralMode=False)
        else:
            z = {c: value for c in 'xyzw'[:dim]}; base.update(m_Value=z, m_DefaultValue=dict(z), m_Labels=[])
        if kind == 'color': base.update(m_ColorMode=0, m_DefaultColor=dict(r=.5, g=.5, b=.5, a=1.0)); t = 'ColorRGBMaterialSlot'
        elif kind == 'normal': base.update(m_Space=2); t = 'NormalMaterialSlot'
        else: t = f'Vector{dim}MaterialSlot'
        return self.obj(SG + t, **base)
    def node(self, type, name, slots, ver=0, x=0, y=0, **k):
        o = self.obj(type, ver, m_Group={'m_Id': ''}, m_Name=name, m_DrawState={'m_Expanded': True, 'm_Position': dict(serializedVersion='2', x=x, y=y, width=200, height=100)},
                     m_Slots=[{'m_Id': s['m_ObjectId']} for s in slots], synonyms=[], m_Precision=0, m_PreviewExpanded=False, m_DismissedVersion=0, m_PreviewMode=0, m_CustomColors={'m_SerializableColors': []}, **k)
        self.nodes.append(o); return o
    def edge(self, a, sa, b, sb): self.edges.append(dict(m_OutputSlot={'m_Node': {'m_Id': a['m_ObjectId']}, 'm_SlotId': sa}, m_InputSlot={'m_Node': {'m_Id': b['m_ObjectId']}, 'm_SlotId': sb}))
    def prop(self, ref, val):
        g = hashlib.md5((self.name + ref).encode()).hexdigest()
        base = dict(m_Guid={'m_GuidSerialized': f'{g[:8]}-{g[8:12]}-{g[12:16]}-{g[16:20]}-{g[20:]}'}, m_Name=ref[1:], m_DefaultRefNameVersion=1, m_RefNameGeneratedByDisplayName=ref[1:], m_DefaultReferenceName=ref, m_OverrideReferenceName=ref, m_GeneratePropertyBlock=True,
                    m_UseCustomSlotLabel=False, m_CustomSlotLabel='', m_DismissedVersion=0, m_Precision=0, overrideHLSLDeclaration=False, hlslDeclarationOverride=0, m_Hidden=False, m_PerRendererData=False, m_customAttributes=[])
        if isinstance(val, str): o = self.obj(SG + 'Internal.Texture2DShaderProperty', 0, **base, m_Value={'m_SerializedTexture': '', 'm_Guid': ''}, isMainTexture=ref == '_BaseMap', useTilingAndOffset=False, useTexelSize=True, m_Modifiable=True, m_DefaultType={'white': 0, 'black': 1, 'grey': 2, 'bump': 3}[val])
        elif isinstance(val, tuple) and len(val) == 5: o = self.obj(SG + 'Internal.ColorShaderProperty', 3, **base, m_Value=dict(zip('rgba', val[:4])), isMainColor=ref == '_BaseColor', m_ColorMode=1 if val[4] == 'hdr' else 0)
        elif isinstance(val, tuple): o = self.obj(SG + 'Internal.Vector4ShaderProperty', 1, **base, m_Value=dict(zip('xyzw', val)))
        else: o = self.obj(SG + 'Internal.Vector1ShaderProperty', 1, **base, m_Value=float(val), m_FloatType=0, m_RangeValues=dict(x=0.0, y=1.0), m_SliderType=0, m_SliderPower=3.0, m_EnumType=0, m_CSharpEnumString='', m_EnumNames=['Default'], m_EnumValues=[0])
        self.props.append(o)

INPUTS = [('UV0', 4, 'UVNode', 'UV', dict(m_OutputChannel=0), 0), ('UV1', 4, 'UVNode', 'UV', dict(m_OutputChannel=3), 0), ('VertexColor', 4, 'VertexColorNode', 'Vertex Color', {}, 0),
          ('PositionWS', 3, 'PositionNode', 'Position', dict(m_Space=4, m_PositionSource=0), 1), ('NormalWS', 3, 'NormalVectorNode', 'Normal Vector', dict(m_Space=2), 0), ('ViewWS', 3, 'ViewDirectionNode', 'View Direction', dict(m_Space=2), 1)]
BLOCKS = {'BaseColor': (3, 'color', 0.5, 'Base Color'), 'NormalWS': (3, 'normal', 0.0, 'Normal (World Space)'), 'Metallic': (1, None, 0.0, 'Metallic'), 'Smoothness': (1, None, 0.5, 'Smoothness'), 'Occlusion': (1, None, 1.0, 'Ambient Occlusion'),
          'Emission': (3, 'color', 0.0, 'Emission'), 'Alpha': (1, None, 1.0, 'Alpha'), 'AlphaClipThreshold': (1, None, 0.5, 'Alpha Clip Threshold'), 'CoatMask': (1, None, 0.0, 'Coat Mask')}

def write(name, props, blocks, transparent=False, clip=False, coat=False, unlit=False, double=False, decals=True, ssr=True, fade=True):
    g = Graph(name)
    for r, v in props.items(): g.prop(r, v)
    ins, outs = [], []
    for i, (n, dim, *_r) in enumerate(INPUTS): ins.append(g.slot(dim, i, n, False))
    for i, b in enumerate(blocks): outs.append(g.slot(BLOCKS[b][0], 100 + i, 'o' + b, True))
    guid = hashlib.md5(f'hlsl{name}'.encode()).hexdigest()
    fn = g.node(SG + 'CustomFunctionNode', f'{name} (Custom Function)', ins + outs, 1, -300, 0, m_SourceType=0, m_FunctionName=name, m_FunctionSource=guid, m_FunctionSourceUsePragmas=True, m_FunctionBody='')
    for i, (n, dim, typ, label, extra, ver) in enumerate(INPUTS):
        s = g.slot(dim, 0, 'Out', True); nd = g.node(SG + typ, label, [s], ver, -700, i * 130, **extra); g.edge(nd, 0, fn, i)
    ctx = []
    for i, b in enumerate(blocks):
        dim, kind, val, label = BLOCKS[b]
        s = g.slot(dim, 0, label, False, 2, kind, val); s['m_ShaderOutputName'] = b
        nd = g.node(SG + 'BlockNode', f'SurfaceDescription.{b}', [s], m_SerializedDescriptor=f'SurfaceDescription.{b}'); ctx.append(nd); g.edge(fn, 100 + i, nd, 0)
    vtx = []
    for b, t in (('Position', 'PositionMaterialSlot'), ('Normal', 'NormalMaterialSlot'), ('Tangent', 'TangentMaterialSlot')):
        s = g.obj(SG + t, 0, m_Id=0, m_DisplayName=b, m_SlotType=0, m_Hidden=False, m_ShaderOutputName=b, m_StageCapability=1, m_Value=dict(x=0.0, y=0.0, z=0.0), m_DefaultValue=dict(x=0.0, y=0.0, z=0.0), m_Labels=[], m_Space=0)
        vtx.append(g.node(SG + 'BlockNode', f'VertexDescription.{b}', [s], m_SerializedDescriptor=f'VertexDescription.{b}'))
    datas = [g.obj(HD + 'BuiltinData', 0, m_Distortion=False, m_DistortionMode=0, m_DistortionDepthTest=True, m_AddPrecomputedVelocity=False, m_TransparentWritesMotionVec=False, m_DepthOffset=False, m_ConservativeDepthOffset=False, m_TransparencyFog=True, m_AlphaTestShadow=False, m_BackThenFrontRendering=False, m_TransparentDepthPrepass=False, m_TransparentDepthPostpass=False, m_TransparentPerPixelSorting=False, m_SupportLodCrossFade=False),
             g.obj(HD + 'SystemData', 0, m_MaterialNeedsUpdateHash=0, m_SurfaceType=1 if transparent else 0, m_RenderingPass=4 if transparent else 1, m_BlendMode=0, m_ZTest=4, m_ZWrite=False, m_TransparentCullMode=0 if double else 2, m_OpaqueCullMode=0 if double else 2, m_SortPriority=0, m_AlphaTest=clip, m_ExcludeFromTUAndAA=False, m_TransparentDepthPrepass=False, m_TransparentDepthPostpass=False, m_SupportLodCrossFade=fade and not transparent, m_DoubleSidedMode=1 if double else 0,
                   m_DOTSInstancing=False, m_CustomVelocity=False, m_Tessellation=False, m_TessellationMode=0, m_TessellationFactorMinDistance=20.0, m_TessellationFactorMaxDistance=50.0, m_TessellationFactorTriangleSize=100.0, m_TessellationShapeFactor=0.75, m_TessellationBackFaceCullEpsilon=-0.25, m_TessellationMaxDisplacement=0.01, m_DebugSymbols=False, m_Version=2, inspectorFoldoutMask=0)]
    if unlit: sub = g.obj(HD + 'HDUnlitSubTarget'); datas.append(g.obj(HD + 'HDUnlitData', 0, m_EnableShadowMatte=False, m_DistortionOnly=False))
    else:
        sub = g.obj(HD + 'HDLitSubTarget')
        datas += [g.obj(HD + 'LightingData', 0, m_NormalDropOffSpace=2, m_BlendPreserveSpecular=True, m_ReceiveDecals=decals, m_ReceiveSSR=ssr, m_ReceiveSSRTransparent=False, m_SpecularAA=not transparent, m_SpecularOcclusionMode=1, m_OverrideBakedGI=False),
                  g.obj(HD + 'HDLitData', 0, m_RayTracing=False, m_MaterialType=0, m_MaterialTypeMask=2, m_RefractionModel=0, m_SSSTransmission=False, m_EnergyConservingSpecular=True, m_ClearCoat=coat)]
    target = g.obj(HD + 'HDTarget', 0, m_ActiveSubTarget={'m_Id': sub['m_ObjectId']}, m_Datas=[{'m_Id': d['m_ObjectId']} for d in datas], m_CustomEditorGUI='', m_SupportVFX=False, m_SupportLineRendering=False)
    cat = g.obj(SG + 'CategoryData', 0, m_Name='', m_ChildObjectList=[{'m_Id': p['m_ObjectId']} for p in g.props])
    ref = lambda l: [{'m_Id': o['m_ObjectId']} for o in l]
    head = {'m_SGVersion': 3, 'm_Type': SG + 'GraphData', 'm_ObjectId': g.id(), 'm_Properties': ref(g.props), 'm_Keywords': [], 'm_Dropdowns': [], 'm_CategoryData': ref([cat]), 'm_Nodes': ref(g.nodes), 'm_GroupDatas': [], 'm_StickyNoteDatas': [], 'm_Edges': g.edges,
            'm_VertexContext': {'m_Position': dict(x=0, y=-200), 'm_Blocks': ref(vtx)}, 'm_FragmentContext': {'m_Position': dict(x=0, y=0), 'm_Blocks': ref(ctx)}, 'm_PreviewData': {'serializedMesh': {'m_SerializedMesh': '{"mesh":{"instanceID":0}}', 'm_Guid': ''}, 'preventRotation': False},
            'm_Path': 'Overdrive', 'm_GraphPrecision': 0, 'm_PreviewMode': 2, 'm_OutputNode': {'m_Id': ''}, 'm_SubDatas': [], 'm_ActiveTargets': ref([target])}
    open(f'{OUT}/{name}.shadergraph', 'w', encoding='utf8', newline='\n').write('\n\n'.join(json.dumps(o, indent=4) for o in [head] + g.objs))
    m = f'{OUT}/{name}.hlsl.meta'
    if not os.path.exists(m): open(m, 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {guid}\nShaderIncludeImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')

LIT = ['BaseColor', 'NormalWS', 'Metallic', 'Smoothness', 'Occlusion', 'Emission']
white = (1, 1, 1, 1, 'ldr'); black = (0, 0, 0, 1, 'hdr')
write('Road', {'_Crossings': 0, '_BaseMap': 'grey', '_NormalMap': 'bump', '_MaskMap': 'white', '_WornBase': 'grey', '_WornNormal': 'bump', '_WornMask': 'white', '_LineMap': 'white', '_Tiling': 0.33, '_WornTiling': 0.25, '_NormalScale': 1, '_BaseTint': white, '_Puddles': 0.5, '_Wear': 0.5, '_LineColor': (.78, .77, .72, 1, 'ldr'),
               '_EdgeInset': 0.45, '_Lanes': 3, '_Rubber': 0.5, '_Lines': 1, '_Length': 1000, '_Dust': 0, '_DustColor': (.5, .4, .28, 1, 'ldr'), '_Shoulder': 0, '_ShoulderMap': 'grey', '_ShoulderNormal': 'bump', '_ShoulderTiling': 0.4, '_ShoulderTint': white}, LIT)
SURF = {'_BaseMap': 'white', '_NormalMap': 'bump', '_MaskMap': 'white', '_EmissionMap': 'white', '_BaseColor': white, '_GlowColor': black, '_Tiling': (1, 1, 0, 0), '_World': 0, '_NormalScale': 1, '_Metallic': 1, '_Smoothness': 1, '_AO': 1, '_Porosity': 0.6, '_Grime': 0.3, '_GrimeColor': (.05, .045, .04, 1, 'ldr'), '_Leaks': 0, '_Macro': 0.25, '_WetScale': 1, '_Coat': 0}
write('Surface', SURF, LIT)
write('SurfaceCutout', {**SURF, '_Cutoff': 0.4, '_Thin': 0, '_Dither': 0}, LIT + ['Alpha', 'AlphaClipThreshold'], clip=True, double=True)
write('Facade', {'_InteriorMap': 'black', '_BaseMap': 'white', '_NormalMap': 'bump', '_MaskMap': 'white', '_EmissionMap': 'black', '_Tint': white, '_Cells': (8, 8, 0, 0), '_LitShare': 0.35, '_WindowNits': 60, '_Grime': 0.4, '_Leaks': 0.5}, LIT)
write('Room', {'_InteriorMap': 'grey', '_RoomSize': (3, 3, 4, 0.0), '_LitShare': 0.45, '_Nits': 90, '_Shop': 0, '_GlassColor': (.012, .015, .016, 1, 'ldr'), '_Dirt': 0.3}, LIT)
write('CarPaint', {'_BaseColor': (.4, .02, .03, 1, 'ldr'), '_FlakeColor': (.8, .3, .3, 1, 'ldr'), '_Metallic': 0.55, '_Smoothness': 0.62, '_Flakes': 0.35, '_Dirt': 0.15, '_DirtColor': (.09, .075, .06, 1, 'ldr'), '_Drops': 0, '_Scratches': 0, '_ScratchMap': 'black', '_Carbon': 0}, LIT + ['CoatMask'], coat=True)
write('CarGlass', {'_BaseColor': (.02, .024, .024, 1, 'ldr'), '_Alpha': 0.35, '_Smoothness': 0.97, '_Drops': 0, '_Smudges': 0.2, '_SmudgeMap': 'black', '_GlowColor': black, '_Cracks': 0}, ['BaseColor', 'NormalWS', 'Metallic', 'Smoothness', 'Emission', 'Alpha'], transparent=True, decals=False)
write('FxLit', {'_BaseMap': 'white', '_BaseColor': white, '_GlowColor': black, '_Smoothness': 0, '_Soft': 0.5, '_Round': 1}, ['BaseColor', 'NormalWS', 'Metallic', 'Smoothness', 'Emission', 'Alpha'], transparent=True, decals=False, double=True)
write('FxGlow', {'_GlowColor': black}, ['BaseColor', 'Emission', 'Alpha'], transparent=True, unlit=True, double=True)
write('FxBend', {'_Drops': 0, '_Amount': 1}, ['BaseColor', 'Emission', 'Alpha'], transparent=True, unlit=True, double=True)
write('Ghost', {'_GlowColor': black}, ['BaseColor', 'Emission', 'Alpha'], transparent=True, unlit=True)
write('Ground', {'_BaseMap': 'grey', '_NormalMap': 'bump', '_MaskMap': 'white', '_AltMap': 'grey', '_AltNormal': 'bump', '_RockMap': 'grey', '_RockNormal': 'bump', '_BaseColor': white, '_AltColor': white, '_RockColor': white, '_Tiling': 0.3, '_AltTiling': 0.3, '_RockTiling': 0.12, '_AltShare': 0.4, '_PatchScale': 0.03,
                 '_SlopeLow': 0.72, '_SlopeHigh': 0.88, '_NormalScale': 1, '_Smoothness': 0.6, '_Porosity': 0.7, '_Track': 0, '_HazeColor': black, '_HazeRange': 4000, '_Snowline': 9999, '_TrackColor': (.3, .25, .2, 1, 'ldr')}, LIT)
write('Water', {'_BaseColor': (.012, .022, .024, 1, 'ldr'), '_NormalMap': 'bump', '_Waves': 0.5, '_Scale': 0.05, '_Foam': 0}, LIT)
write('Cloud', {'_BaseColor': (.9, .91, .93, 1, 'ldr')}, LIT)
print('ok')
