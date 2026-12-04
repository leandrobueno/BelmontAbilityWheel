using T = System.Collections.Generic.Dictionary<string, string>;

namespace AbilityWheel;

// The rows new in 1.9.0: the space between the wheels, and switching with the D-pad.
internal static partial class Texts
{
    internal static readonly T Gap = new()
    {
        ["en"] = "Space between the wheels", ["fr"] = "Espace entre les roues", ["de"] = "Abstand zwischen den Rädern",
        ["es"] = "Espacio entre las ruedas", ["it"] = "Spazio tra le ruote", ["pt-BR"] = "Espaço entre as rodas",
        ["ru"] = "Расстояние между колёсами", ["ja"] = "ホイールの間隔", ["ko"] = "바퀴 사이 간격",
        ["zh-CN"] = "轮盘间距", ["zh-TW"] = "輪盤間距",
    };

    internal static readonly T GapHint = new()
    {
        ["en"] = "How far apart the two wheels are when both show. All the way up puts the second wheel on the left side of the screen.",
        ["fr"] = "L'écart entre les deux roues quand elles s'affichent ensemble. Au maximum, la seconde roue passe du côté gauche de l'écran.",
        ["de"] = "Wie weit die beiden Räder auseinanderliegen, wenn beide zu sehen sind. Ganz oben steht das zweite Rad auf der linken Seite des Bildschirms.",
        ["es"] = "La separación entre las dos ruedas cuando se muestran juntas. Al máximo, la segunda rueda pasa al lado izquierdo de la pantalla.",
        ["it"] = "La distanza tra le due ruote quando compaiono insieme. Al massimo, la seconda ruota passa sul lato sinistro dello schermo.",
        ["pt-BR"] = "A distância entre as duas rodas quando aparecem juntas. No máximo, a segunda roda vai para o lado esquerdo da tela.",
        ["ru"] = "Расстояние между двумя колёсами, когда видны оба. На максимуме второе колесо переходит на левую сторону экрана.",
        ["ja"] = "両方のホイールが表示されるときの間隔。最大にすると、2つ目のホイールが画面の左側に表示されます。",
        ["ko"] = "두 바퀴가 함께 표시될 때의 간격입니다. 최대로 하면 두 번째 바퀴가 화면 왼쪽에 표시됩니다.",
        ["zh-CN"] = "两个轮盘同时显示时的间距。调到最大时,第二轮盘显示在屏幕左侧。",
        ["zh-TW"] = "兩個輪盤同時顯示時的間距。調到最大時，第二輪盤顯示在螢幕左側。",
    };

    internal static readonly T DpadCycle = new()
    {
        ["en"] = "Switch with the D-pad", ["fr"] = "Changer avec la croix directionnelle",
        ["de"] = "Mit dem Steuerkreuz wechseln", ["es"] = "Cambiar con la cruceta",
        ["it"] = "Cambia con la croce direzionale", ["pt-BR"] = "Trocar com o direcional", ["ru"] = "Смена крестовиной",
        ["ja"] = "方向ボタンで切り替え", ["ko"] = "방향 버튼으로 전환", ["zh-CN"] = "用方向键切换", ["zh-TW"] = "用方向鍵切換",
    };

    internal static readonly T DpadCycleHint = new()
    {
        ["en"] = "Up/down: previous or next card on the wheels. Left/right: previous or next weapon. Slots on the D-pad move to the right stick. Always: the D-pad no longer moves Rose.",
        ["fr"] = "Haut/bas : carte précédente ou suivante. Gauche/droite : arme précédente ou suivante. Les emplacements de la croix passent au stick droit. Toujours : la croix ne déplace plus Rose.",
        ["de"] = "Oben/unten: vorherige oder nächste Karte. Links/rechts: vorherige oder nächste Waffe. Plätze auf dem Steuerkreuz wandern auf den rechten Stick. Immer: Das Steuerkreuz bewegt Rose nicht mehr.",
        ["es"] = "Arriba/abajo: carta anterior o siguiente. Izquierda/derecha: arma anterior o siguiente. Las casillas de la cruceta pasan al stick derecho. Siempre: la cruceta ya no mueve a Rose.",
        ["it"] = "Su/giù: carta precedente o successiva. Sinistra/destra: arma precedente o successiva. Gli slot sulla croce direzionale passano alla levetta destra. Sempre: la croce non muove più Rose.",
        ["pt-BR"] = "Cima/baixo: carta anterior ou seguinte. Esquerda/direita: arma anterior ou seguinte. Os espaços no direcional passam para o analógico direito. Sempre: o direcional deixa de mover Rose.",
        ["ru"] = "Вверх/вниз: предыдущая или следующая карта. Влево/вправо: предыдущее или следующее оружие. Ячейки с крестовины переходят на правый стик. Всегда: крестовина больше не управляет движением.",
        ["ja"] = "上下：前後のカードに切り替え。左右：前後の武器に切り替え。方向ボタンに割り当てたスロットは右スティックに移ります。常に：方向ボタンで移動できなくなります。",
        ["ko"] = "위아래: 이전 카드와 다음 카드로 전환합니다. 좌우: 이전 무기와 다음 무기로 전환합니다. 방향 버튼에 지정한 슬롯은 오른쪽 아날로그로 옮겨집니다. 항상: 방향 버튼으로 이동할 수 없습니다.",
        ["zh-CN"] = "上下:切换到上一张或下一张卡牌。左右:切换到上一把或下一把武器。设在方向键上的位置会移到右摇杆。始终:方向键不再控制移动。",
        ["zh-TW"] = "上下：切換到上一張或下一張卡牌。左右：切換到上一把或下一把武器。設在方向鍵上的位置會移到右搖桿。始終：方向鍵不再控制移動。",
    };

    // The first choice of Switch with the D-pad; the others are WhileHeld and Always.
    internal static readonly T Off = new()
    {
        ["en"] = "Off", ["fr"] = "Désactivé", ["de"] = "Aus", ["es"] = "Desactivado", ["it"] = "Disattivato",
        ["pt-BR"] = "Desativado", ["ru"] = "Выкл.", ["ja"] = "オフ", ["ko"] = "끄기", ["zh-CN"] = "关闭", ["zh-TW"] = "關閉",
    };
}
