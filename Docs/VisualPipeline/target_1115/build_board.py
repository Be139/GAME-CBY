# Builds the single-file target board: build_board.py  (images are embedded so the page opens anywhere)
import base64, io, os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "tools", "_work", "target", "out")
FAC = os.path.join(HERE, "..", "tools", "_work", "target", "facades")
SHOTS = "E:/桌面/作品集排版视觉/02_排版优化/素材库/04_HEARTH_Unity截图_2026-11-10"
IMG = os.path.join(HERE, "img")
os.makedirs(IMG, exist_ok=True)


def uri(path, width=1280, q=82, keep=None):
    im = Image.open(path).convert("RGB")
    if im.width > width:
        im = im.resize((width, im.height * width // im.width), Image.LANCZOS)
    if keep:
        im.save(os.path.join(IMG, keep + ".jpg"), quality=90)
    b = io.BytesIO(); im.save(b, "JPEG", quality=q, optimize=True)
    return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()


def palette(path, n=5):
    im = Image.open(path).convert("RGB").resize((96, 54)).quantize(n, method=Image.MEDIANCUT)
    pal = im.getpalette()[:n * 3]; counts = sorted(im.getcolors(), reverse=True)
    return ["#%02x%02x%02x" % tuple(pal[i * 3:i * 3 + 3]) for _, i in counts]


# id, title, where, kind, added, todo
SCENES = [
    ("H01", "城市封面", "作品集第一眼；所有窗外的远景也是这套", "real",
     ["远景雾：远处的楼一层层变淡，有了纵深", "太阳压到接近地平线，楼变成蓝灰剪影，只有主角这栋留一点余晖", "亮窗减半、以暖色为主，不再是彩色噪点", "地平线留一条暖色余晖"],
     ["封面机位改成长焦低机位，把 17 楼那扇暖窗做成焦点", "主角这栋楼 17 层的外立面（现在从外面看是剖面）", "中景楼顶的水箱、外机、天线"]),
    ("S2", "入口街道", "从街上看大堂；玩家在大堂玻璃边也能看到这条街", "block",
     ["路灯有光晕和光锥", "斑马线", "远处街对面有亮着的店铺", "大堂成为街上最亮的东西"],
     ["路面积水反光、井盖、排水沟", "自动售货机、自行车、信号灯等街道小物", "树现在是黑块，要加轮廓光"]),
    ("S4", "街对面", "站在大堂门口人行道看对面", "block",
     ["街对面原来是空地，现在是一排 3–5 层的店铺", "店面的光洒到对面人行道上"],
     ["方盒换成有凹凸的店面：雨棚、招牌、门斗、空调外机", "店里的陈设和人影"]),
    ("L1", "大堂 · 出生点", "游戏开始的第一个画面", "real",
     ["头顶的平光压暗，吊灯下的暖光池变明显", "吊灯有光晕和光锥", "四角压暗"],
     ["前台背景墙和 HEARTH 标识", "墙面分缝、导视牌", "地面改成能映出灯光的石材"]),
    ("L3", "大堂 · 休息区", "走向电梯的路上", "real",
     ["暖光池里的人物和机器人成为焦点", "柱子和夹层退到暗处，空间有了前后"],
     ["人物和机器人的精细度", "夹层栏杆和吊顶细节"]),
    ("L4", "大堂 · 看向街道", "大堂东侧玻璃", "block",
     ["窗外有了亮着的店面和斑马线", "吊灯光晕"],
     ["玻璃上的室内倒影", "窗外偶尔经过的车灯"]),
    ("E1", "电梯口", "进电梯前", "real",
     ["只有整体调色，和现在几乎一样"],
     ["这里靠灯光解决不了，需要补内容：楼层显示屏、发光呼梯按钮、门套灯带、楼层标识"]),
    ("H03", "17 楼走廊", "出电梯后走向各户", "real",
     ["壁灯和顶灯有光晕和光锥", "终端屏幕的青光洒到墙和地上，成为走廊焦点", "尽头压暗，有纵深"],
     ["左侧大面空墙：护墙板、门牌、信报箱、消防箱", "各户门缝下透出的光", "地毯纹理"]),
    ("C3", "17 楼空中休息厅", "走廊南端，能看到城市", "real",
     ["窗外城市有了远景雾和层次", "广告牌成为暖色主体"],
     ["顶灯换成更有设计的灯具", "栏杆外近处楼顶的细节"]),
    ("H10", "17F01 · Noah 的房间", "机器人视角回放", "real",
     ["月光穿过百叶窗的光束", "台灯光晕", "打开了这个视角原本关着的后期"],
     ["回放专用的青色机器视觉调色（见 UI 部分）"]),
    ("B2", "17F02", "第二户", "real",
     ["只加了整体调色和窗外远景"],
     ["这一户还没有单独布光：需要定一个主体（餐桌上没动的饭菜），给它一束光", "落地灯光晕、窗光束"]),
    ("H05", "17F03 · 客厅", "检查常开的陪伴单元", "real",
     ["机器人屏幕发光，成为全屋最亮的东西", "百叶窗光束和地上的条纹更明显", "其余压暗"],
     ["机器人屏幕上的表情或待机画面", "前景饮水机挪开或换成低矮物件"]),
    ("H13", "17F04 · Lily 的门缝", "结尾的叙事主图", "real",
     ["门缝和台灯的光晕", "对比加强，暗部更沉"],
     ["门缝里的浮尘光束", "门内隐约的人影或机器人影子"]),
    ("H17", "17F04 · 自己家", "最终选择前", "real",
     ["整体调色，暗部更沉"],
     ["冷暖对撞：窗外广告牌的冷洋红对门缝的暖光", "玄关镜子里的倒影"]),
]
KIND = {"real": '<span class="tag t-real">引擎实拍</span>', "block": '<span class="tag t-block">体块示意</span><span class="tag t-real">其余为引擎实拍</span>'}

cards, script = [], []
for i, (sid, title, where, kind, added, todo) in enumerate(SCENES, 1):
    now = uri(f"{OUT}/{sid}_now.jpg", keep=sid + "_now"); tgt = uri(f"{OUT}/{sid}_t2.jpg", keep=sid + "_target")
    cards.append(f'''<div class="card"><h3>{i}. {title}</h3><div class="where">{where} · {KIND[kind]}</div>
<div class="cmp"><img src="{now}" alt="现在"><img class="after" data-id="{sid}_t2" src="{tgt}" alt="目标"><i class="bar"></i><span class="lab l">现在</span><span class="lab r">目标</span><input type="range" min="0" max="100" value="50" aria-label="{title} 对比"></div>
<div class="two"><div><h4>目标图里加了什么</h4><ul>{"".join(f"<li>{a}</li>" for a in added)}</ul></div><div><h4><span class="tag t-todo">还没体现</span>实施时要做</h4><ul>{"".join(f"<li>{a}</li>" for a in todo)}</ul></div></div></div>''')
    if sid not in ("S4", "L1", "L4", "E1", "B2", "C3", "H17"):
        pal = palette(f"{OUT}/{sid}_t2.jpg")
        script.append(f'<figure><img src="{uri(f"{OUT}/{sid}_t2.jpg", 320, 78)}" alt=""><div class="pal">{"".join(f"<i style=background:{c}></i>" for c in pal)}</div><figcaption>{title}</figcaption></figure>')

html = open(os.path.join(HERE, "board_template.html"), encoding="utf-8").read()
html = html.replace("@@SCENES@@", "\n".join(cards)).replace("@@SCRIPT@@", "\n".join(script))
html = html.replace("@@row_E@@", uri(f"{FAC}/row_E.jpg", 1280, 85)).replace("@@L4_t2@@", uri(f"{OUT}/L4_t2.jpg"))
for k, f in (("UI_H03", "H03_corridor_hud.png"), ("UI_H09", "H09_replay_0247.png"), ("UI_H12b", "H12b_disposition_choice.png")):
    html = html.replace(f"@@{k}@@", uri(f"{SHOTS}/{f}"))
dst = os.path.join(HERE, "..", "目标效果板_2026-11-15.html")
open(dst, "w", encoding="utf-8").write(html)
print("board", round(os.path.getsize(dst) / 1e6, 2), "MB")
