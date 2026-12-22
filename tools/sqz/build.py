"""Regenerate both NT8 adapter classes from a shared settings inventory."""
from pathlib import Path
import json, re

here = Path(__file__).resolve().parent
root = here.parents[1]
inputs = json.loads((here / 'inputs.json').read_text())
engine = (root / 'src/Core/ArtemisEngine.cs').read_text()
fields = engine.split('class Settings')[1].split('}')[0]
calc = [x['name'] for x in inputs if re.search(r'\b' + x['name'] + r'\b', fields)]
assert len(calc) == 25, calc
assert len({x['name'] for x in inputs}) == len(inputs) == 66
render = (here / 'Rendering.cs.in').read_text()
adapter = (here / 'Adapter.cs.in').read_text()
assert all(x in adapter or x in calc or x in render or x in (here/'Alerts.cs.in').read_text()
           for x in (i['name'] for i in inputs))

# NT property names must be unique even when groups differ.
labels = dict(MomLen='Momentum Length', FluxLen='Flux Length',
              AlrtDivReg='Alert on Regular Divergence', AlrtDivHid='Alert on Hidden Divergence',
              MtfPos='MTF Panel Position', MtfSize='MTF Panel Text Size',
              DashPos='Dashboard Position', DashSize='Dashboard Text Size')
assert len({labels.get(x['name'], x['title']) for x in inputs}) == len(inputs)

def build(visual):
    name = 'ArtemisSqueeze' + ('' if visual else 'Data')
    folder = 'Visual' if visual else 'NonVisual'
    defaults, properties, converters, usings = [], [], [], []
    for order, item in enumerate(inputs):
        key, kind, title, group, values = (item[k] for k in ('name','type','title','group','values'))
        title = labels.get(key, title)
        defaults.append(f'                {key} = {json.dumps(item["default"])};')
        if not visual and key not in calc and key != 'MtfPreset':
            # Preserve the full property schema. Presentation switches are inert
            # and do not enlarge the data host's strategy factory signature.
            properties.append(f'        [Browsable(false), XmlIgnore]\n        public {kind} {key} {{ get; set; }}')
            continue
        attrs = ['NinjaScriptProperty']
        if kind == 'string':
            converter = f'{name}{key}Converter'
            attrs.append(f'TypeConverter(typeof({converter}))')
            choices = ', '.join(map(json.dumps,values))
            converters.append(f'''    public sealed class {converter} : StringConverter
    {{
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) {{ return true; }}
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) {{ return true; }}
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {{
            return new StandardValuesCollection(new string[] {{ {choices} }});
        }}
    }}''')
        elif values:
            attrs.append(f'Range({values[0]}, {values[1]})')
        attrs.append(f'Display(Name = "{title}", GroupName = "{group}", Order = {order})')
        properties.append('        [' + ']\n        ['.join(attrs) + ']\n' +
                          f'        public {kind} {key} {{ get; set; }}')
    body = ''
    if visual:
        usings = ['using NinjaTrader.Cbi;'] + [u for u in render.splitlines()
            if u.startswith('using ') and u not in adapter]
        body = (here / 'Alerts.cs.in').read_text() + '\n' + render.split(' : Indicator\n    {\n')[1].rsplit('\n    }',1)[0]
    text = adapter
    for tag, value in dict(NAME=name, MODE='visual' if visual else 'strategy data',
        USINGS='\n'.join(usings), DEFAULTS='\n'.join(defaults),
        CONFIGURE='                ConfigureRendering();' if visual else '                IsOverlay = true;',
        SETTINGS=',\n'.join('                    '+key+' = this.'+key for key in calc),
        REWIND='                ResetRendering();' if visual else '',
        LOAD='                LoadRendering();' if visual else '',
        TERMINATE='            else if (State == State.Terminated) DisposeRendering();' if visual else '',
        PUBLISH='            RenderBar(r, barsAgo);\n            CheckAlerts(r);' if visual else '',
        PROPERTIES='\n\n'.join(properties), VISUAL=body).items():
        text = text.replace('@'+tag+'@', value)
    text = text.rstrip()[:-1] + '\n' + '\n\n'.join(converters) + '\n}\n'
    (root / 'src' / folder / (name + '.cs')).write_text(text)

build(False)
build(True)
