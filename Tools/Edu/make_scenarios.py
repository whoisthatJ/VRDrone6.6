# Writes the ten ready scenario templates (EDU_PLAN section 7) and their texts.
#   python Tools/Edu/make_scenarios.py
# A template holds rules, not positions: the simulator lays it out on a place from the place's profile and a seed.
# Texts: English is the key; Kazakh needs a native speaker's review.
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', 'StreamingAssets', 'Edu', 'Scenarios')
SHEET = os.path.join(ROOT, 'Assets', '_Project', 'Localization', 'Text', 'edu-scenarios.tsv')

# id, kind, count, radius, height, spacing, night, title (en, kk, ru), briefing (en, kk, ru)
SCENARIOS = [
    ('s01-missing-hikers', 'search', 5, 50, 18, 15, False,
     ('Missing hikers', 'Жоғалған саяхатшылар', 'Пропавшие туристы'),
     ('Five hikers did not come back. Search the area inside the blue line. When you see a person, put them in the middle of the picture and mark them (F). Then come back and land.',
      'Бес саяхатшы қайтып оралмады. Көк сызықтың ішіндегі аумақты іздеңіз. Адамды көрсеңіз, оны кадрдың ортасына алып, белгілеңіз (F). Содан кейін оралып, қоныңыз.',
      'Пять туристов не вернулись. Обыщите участок внутри синей линии. Увидев человека, наведите на него центр кадра и отметьте (F). Затем вернитесь и сядьте.')),
    ('s02-night-search', 'search', 4, 45, 18, 15, True,
     ('Night search', 'Түнгі іздеу', 'Ночной поиск'),
     ('It is dark and people are still out there. Switch on the thermal view (H): a warm body glows in it. Search the area inside the blue line and mark each person (F).',
      'Қараңғы, ал адамдар әлі сол жақта. Жылу көрінісін қосыңыз (H): жылы дене онда жарқырайды. Көк сызықтың ішіндегі аумақты іздеп, әр адамды белгілеңіз (F).',
      'Темно, а люди всё ещё там. Включите тепловизор (H): тёплое тело в нём светится. Обыщите участок внутри синей линии и отметьте каждого человека (F).')),
    ('s03-structure-check', 'structure', 4, 40, 20, 14, False,
     ('Structure check', 'Құрылымды тексеру', 'Осмотр конструкции'),
     ('The mast has marked defects on its sides, at different heights. Photograph each one (P) from 4 to 9 m, level with it, with the mark in the middle of the picture. Do not touch the mast.',
      'Діңгектің бүйірлерінде әртүрлі биіктікте белгіленген ақаулар бар. Әрқайсысын 4-9 м қашықтықтан, сол деңгейден, белгіні кадрдың ортасына алып суретке түсіріңіз (P). Діңгекке тимеңіз.',
      'На сторонах мачты на разной высоте отмечены дефекты. Сфотографируйте каждый (P) с 4-9 м, на его уровне, держа метку в центре кадра. Мачты не касайтесь.')),
    ('s04-line-patrol', 'line', 3, 50, 16, 14, False,
     ('Line patrol', 'Желіні аралау', 'Обход линии'),
     ('Fly along the line of poles from the first to the last, 8 m to its side. Some poles carry a marked fault near the top: stop abreast, face the pole and photograph the fault (P).',
      'Бағандар желісін біріншісінен соңғысына дейін, одан 8 м қашықтықта бойлай ұшыңыз. Кейбір бағандардың ұшына жақын жерде ақау белгіленген: тұсына тоқтап, бағанға бұрылып, ақауды суретке түсіріңіз (P).',
      'Пролетите вдоль линии опор от первой до последней, в 8 м сбоку от неё. На некоторых опорах у вершины отмечена неисправность: остановитесь напротив, повернитесь к опоре и сфотографируйте её (P).')),
    ('s05-fire-recon', 'fire', 3, 45, 18, 16, False,
     ('Fire recon', 'Өртті барлау', 'Разведка пожара'),
     ('There is fire in the area. Find every seat of fire by its smoke and mark it (F) from outside its orange ring. Then fly once round the whole fire area, outside the rings.',
      'Аумақта өрт бар. Түтініне қарап әр өрт ошағын тауып, оны қызғылт сары шеңбердің сыртынан белгілеңіз (F). Содан кейін шеңберлердің сыртымен бүкіл өрт аумағын бір рет айналып ұшыңыз.',
      'На участке пожар. Найдите по дыму каждый очаг и отметьте его (F), не заходя за оранжевое кольцо. Затем облетите весь участок пожара по кругу снаружи колец.')),
    ('s06-flood-rescue', 'flood', 3, 45, 14, 16, False,
     ('Flood rescue', 'Су тасқынынан құтқару', 'Спасение при наводнении'),
     ('The water is rising and people are stranded. Fly to each person, stop over them, come down low and drop a rescue kit (B) within 4 m of them. A new kit is on the hook as soon as the last one has landed.',
      'Су көтеріліп жатыр, адамдар қоршауда қалды. Әр адамға ұшып барып, үстіне тоқтап, төмен түсіп, одан 4 м шегінде құтқару жинағын тастаңыз (B). Алдыңғысы жерге түскен бойда ілгекте жаңа жинақ болады.',
      'Вода поднимается, люди отрезаны. Подлетите к каждому, остановитесь над ним, снизьтесь и сбросьте спасательный набор (B) не дальше 4 м от него. Новый набор появляется на подвесе, как только предыдущий приземлился.')),
    ('s07-perimeter-patrol', 'patrol', 6, 45, 16, 14, False,
     ('Perimeter patrol', 'Периметрді күзету', 'Патрулирование периметра'),
     ('Fly the route through the checkpoints (the blue beams) in order and on time: wait at a checkpoint if you are early. Anyone inside the orange ring is an intruder: photograph them (P).',
      'Бақылау нүктелері (көк сәулелер) арқылы маршрутты ретімен және уақытында ұшып өтіңіз: ерте келсеңіз, нүктеде күтіңіз. Қызғылт сары шеңбердің ішіндегі кез келген адам - бөгде адам: оны суретке түсіріңіз (P).',
      'Пролетите маршрут через контрольные точки (синие лучи) по порядку и по времени: если прилетели рано, подождите на точке. Любой внутри оранжевого кольца - нарушитель: сфотографируйте его (P).')),
    ('s08-follow-shot', 'follow', 1, 40, 14, 14, False,
     ('Follow shot', 'Қозғалыстағы нысанды түсіру', 'Съёмка с сопровождением'),
     ('A walker goes from one blue mark to the other and back. Fly beside them at their speed and keep them in the picture all the way, with smooth sticks. The film starts when they set off.',
      'Жаяу адам бір көк белгіден екіншісіне барып, қайтады. Оның жылдамдығымен қатар ұшып, таяқшаларды баяу қозғап, оны бүкіл жол бойы кадрда ұстаңыз. Түсірілім ол жолға шыққанда басталады.',
      'Пешеход идёт от одной синей метки до другой и обратно. Летите рядом с его скоростью и держите его в кадре весь путь, плавно работая стиками. Съёмка начинается, когда он трогается.')),
    ('s09-area-survey', 'survey', 1, 40, 20, 14, False,
     ('Area survey', 'Аумақты түсіру', 'Съёмка участка'),
     ('Photograph the green area for a map: fly straight strips side by side over all of it, at one height, the camera looking straight down.',
      'Карта жасау үшін жасыл аумақты түсіріңіз: камераны тік төмен қаратып, бір биіктікте, бүкіл аумақтың үстінен қатар-қатар түзу жолақтармен ұшыңыз.',
      'Снимите зелёный участок для карты: пролетите над ним прямыми параллельными полосами на одной высоте, камера смотрит прямо вниз.')),
    ('s10-parcel-run', 'parcel', 2, 55, 16, 14, False,
     ('Parcel run', 'Сәлемдеме жеткізу', 'Доставка посылки'),
     ('Carry the parcel to the pad at the far side. The red volumes are closed air: fly round them. Stop over the pad, come down low, and drop the parcel (B) on it. Then fly back and land.',
      'Сәлемдемені арғы жақтағы алаңға жеткізіңіз. Қызыл көлемдер - жабық әуе кеңістігі: оларды айналып ұшыңыз. Алаңның үстіне тоқтап, төмен түсіп, сәлемдемені соған тастаңыз (B). Содан кейін қайтып, қоныңыз.',
      'Доставьте посылку на площадку на дальней стороне. Красные объёмы - закрытое воздушное пространство: облетите их. Остановитесь над площадкой, снизьтесь и сбросьте посылку (B) на неё. Затем вернитесь и сядьте.')),
]

# What the builder itself writes on a scenario: the score lines and their tips.
TEXTS = [
    ('Area covered', 'Қамтылған аумақ', 'Покрытие участка'),
    ('Battery left', 'Қалған батарея', 'Остаток батареи'),
    ('Checkpoints reached on time', 'Уақытында жеткен бақылау нүктелері', 'Контрольные точки вовремя'),
    ('Defects photographed from 4 to 9 m', '4-9 м-ден түсірілген ақаулар', 'Дефекты, снятые с 4-9 м'),
    ('Edge of the fire flown round', 'Өрт шетін айналып ұшу', 'Облёт кромки пожара'),
    ('False reports', 'Жалған хабарлар', 'Ложные отметки'),
    ('Faults photographed', 'Түсірілген ақаулар', 'Сфотографированные неисправности'),
    ('Height kept within 3 m', 'Биіктікті 3 м шегінде ұстау', 'Высота в пределах 3 м'),
    ('Intruders photographed', 'Түсірілген бөгде адамдар', 'Сфотографированные нарушители'),
    ('Keeping 8 m from the line', 'Желіден 8 м қашықтықты ұстау', 'Удержание 8 м от линии'),
    ('Kits set down within 4 m of a person', 'Адамнан 4 м шегінде тасталған жинақтар', 'Наборы в 4 м от человека'),
    ('Line flown along', 'Желі бойымен ұшу', 'Пролёт вдоль линии'),
    ('Parcel within 2.5 m of the mark', 'Сәлемдеме белгіден 2,5 м шегінде', 'Посылка в 2,5 м от метки'),
    ('People found', 'Табылған адамдар', 'Найдено людей'),
    ('Seats of fire located', 'Табылған өрт ошақтары', 'Найдено очагов'),
    ('Smooth sticks', 'Таяқшаларды баяу қозғау', 'Плавность стиков'),
    ('Subject in the picture', 'Нысан кадрда', 'Объект в кадре'),
    ('Time inside a no-fly zone', 'Ұшуға тыйым салынған аймақтағы уақыт', 'Время в запретной зоне'),
    ('Time taken', 'Жұмсалған уақыт', 'Затраченное время'),
    ('Time too near the fire', 'Өртке тым жақын болған уақыт', 'Время слишком близко к огню'),
    ('Touching the mast', 'Діңгекке тию', 'Касания мачты'),
    # A teacher's own scenario (ScenarioDraft).
    ('Loads set down within 3 m of a pad', 'Алаңнан 3 м шегінде қойылған жүктер', 'Грузы в 3 м от площадки'),
    ('Checkpoints reached in order', 'Ретімен өтілген бақылау нүктелері', 'Контрольные точки по порядку'),
    ('Time inside a closed zone', 'Жабық аймақтағы уақыт', 'Время в закрытой зоне'),
    ('Switch the thermal view on (H): a person glows in it. Fly the whole area in strips, then mark each one in the middle of the picture.',
     'Жылу көрінісін қосыңыз (H): адам онда жарқырайды. Бүкіл аумақты жолақтармен ұшып өтіп, әрқайсысын кадрдың ортасында белгілеңіз.',
     'Включите тепловизор (H): человек в нём светится. Пролетите весь участок полосами и отметьте каждого в центре кадра.'),
    ('Fly the whole area in strips, look down at an angle, and mark each person in the middle of the picture.',
     'Бүкіл аумақты жолақтармен ұшып өтіп, төмен бұрышпен қарап, әр адамды кадрдың ортасында белгілеңіз.',
     'Пролетите весь участок полосами, смотрите вниз под углом и отмечайте каждого человека в центре кадра.'),
    ('Mark only when the person is in the middle of the picture: a mark at nothing sends the rescuers the wrong way.',
     'Адам кадрдың ортасында болғанда ғана белгілеңіз: бос жерге қойылған белгі құтқарушыларды қате жаққа жібереді.',
     'Отмечайте, только когда человек в центре кадра: отметка в пустоту отправит спасателей не туда.'),
    ('Stop level with the mark, 4 to 9 m from it, with the mark in the middle of the picture, then take the photo (P).',
     'Белгінің деңгейінде, одан 4-9 м қашықтықта тоқтап, белгіні кадрдың ортасына алып, суретке түсіріңіз (P).',
     'Остановитесь на уровне метки, в 4-9 м от неё, метка в центре кадра, и сделайте снимок (P).'),
    ('Keep your distance from the mast: move sideways round it, never towards it.',
     'Діңгектен қашықтықты сақтаңыз: оны бүйірлеп айналыңыз, ешқашан оған қарай ұшпаңыз.',
     'Держите дистанцию до мачты: обходите её боком, никогда не летите на неё.'),
    ('Fly the whole line from the first pole to the last, beside it, never over it.',
     'Бүкіл желіні бірінші бағаннан соңғысына дейін, оның үстімен емес, жанымен ұшып өтіңіз.',
     'Пролетите всю линию от первой опоры до последней, сбоку от неё, но не над ней.'),
    ('Pick a mark on the ground 8 m from the poles and fly along it; small early corrections keep the distance.',
     'Жерден бағандардан 8 м жердегі бағдарды таңдап, соның бойымен ұшыңыз; ерте жасалған шағын түзетулер қашықтықты сақтайды.',
     'Выберите на земле ориентир в 8 м от опор и летите вдоль него; небольшие ранние поправки удерживают дистанцию.'),
    ('A fault is a marked patch near the top of a pole. Stop abreast of it, turn to face the pole, and photograph the patch (P).',
     'Ақау - бағанның ұшына жақын белгіленген дақ. Тұсына тоқтап, бағанға бұрылып, дақты суретке түсіріңіз (P).',
     'Неисправность - это отмеченное пятно у вершины опоры. Остановитесь напротив, повернитесь к опоре и сфотографируйте пятно (P).'),
    ('Smoke shows where a seat is. From outside the orange ring, put the flames in the middle of the picture and mark them (F).',
     'Түтін ошақтың қайда екенін көрсетеді. Қызғылт сары шеңбердің сыртынан жалынды кадрдың ортасына алып, белгілеңіз (F).',
     'Дым показывает, где очаг. Не заходя за оранжевое кольцо, наведите центр кадра на пламя и отметьте его (F).'),
    ('Fly all the way round the fire area, a steady distance outside the orange rings.',
     'Өрт аумағын қызғылт сары шеңберлердің сыртымен, бірқалыпты қашықтықта толық айналып ұшыңыз.',
     'Облетите участок пожара полностью, на ровном расстоянии снаружи оранжевых колец.'),
    ('The air over a fire is hot and rough. Stay outside the orange rings, however good the view from inside.',
     'Өрттің үстіндегі ауа ыстық әрі тынышсыз. Ішінен қанша жақсы көрінсе де, қызғылт сары шеңберлердің сыртында болыңыз.',
     'Воздух над пожаром горячий и неспокойный. Оставайтесь снаружи оранжевых колец, как бы хорошо ни было видно изнутри.'),
    ('Come to a stop over the person, low, and only then let the kit go (B): a kit dropped on the move lands far ahead.',
     'Адамның үстіне, төменде тоқтап, содан кейін ғана жинақты жіберіңіз (B): қозғалыста тасталған жинақ алысқа түседі.',
     'Остановитесь над человеком, низко, и только тогда сбрасывайте набор (B): сброшенный на ходу набор улетит далеко вперёд.'),
    ('The load costs battery. Take the people in the order of a short round trip.',
     'Жүк батареяны жейді. Адамдарға қысқа айналма жолдың ретімен барыңыз.',
     'Груз расходует батарею. Облетайте людей в порядке короткого кругового маршрута.'),
    ('A patrol keeps to its times: fly at a steady speed, and wait at a checkpoint if you are early.',
     'Күзет өз уақытын сақтайды: бірқалыпты жылдамдықпен ұшыңыз, ерте келсеңіз, бақылау нүктесінде күтіңіз.',
     'Патруль держит график: летите с ровной скоростью и подождите на точке, если прилетели рано.'),
    ('Anyone inside the orange ring is an intruder. Turn to them, tilt the camera until they are in the middle of the picture, zoom in if you need to, and take the photo (P).',
     'Қызғылт сары шеңбердің ішіндегі кез келген адам - бөгде адам. Оған бұрылып, ол кадрдың ортасына келгенше камераны еңкейтіп, қажет болса жақындатып, суретке түсіріңіз (P).',
     'Любой внутри оранжевого кольца - нарушитель. Повернитесь к нему, наклоните камеру, чтобы он был в центре кадра, при необходимости приблизьте и сделайте снимок (P).'),
    ('Fly beside the walker at their speed, 8 to 15 m away, camera tilted down at them; follow with small, early movements.',
     'Жаяу адамның жанында, оның жылдамдығымен, 8-15 м қашықтықта, камераны оған еңкейтіп ұшыңыз; шағын, ерте қимылдармен ілесіңіз.',
     'Летите рядом с пешеходом с его скоростью, в 8-15 м, камера наклонена на него; сопровождайте небольшими ранними движениями.'),
    ('A film shot is spoiled by jerks. Move the sticks slowly, and let the drone settle before you correct again.',
     'Кадрды жұлқыныстар бұзады. Таяқшаларды баяу қозғап, қайта түзетпес бұрын дронның тынышталуын күтіңіз.',
     'Рывки портят кадр. Двигайте стики медленно и дайте дрону успокоиться, прежде чем поправлять снова.'),
    ("Fly straight strips side by side, each a little less than the picture's width from the last, right across the green area.",
     'Жасыл аумақтың үстінен қатар-қатар түзу жолақтармен ұшыңыз, әрқайсысы алдыңғысынан кадр енінен сәл аз қашықтықта болсын.',
     'Летите прямыми параллельными полосами через весь зелёный участок, каждая чуть ближе ширины кадра от предыдущей.'),
    ('A map is made of pictures taken from one height. Hold the height with the altitude hold and leave the left stick alone.',
     'Карта бір биіктіктен түсірілген суреттерден жасалады. Биіктікті ұстау режимімен биіктікті сақтап, сол жақ таяқшаға тимеңіз.',
     'Карта составляется из снимков с одной высоты. Держите высоту режимом удержания и не трогайте левый стик.'),
    ('Stop over the mark, come down low, and let the parcel go (B) only when the drone is still.',
     'Белгінің үстіне тоқтап, төмен түсіп, дрон қозғалмай тұрғанда ғана сәлемдемені жіберіңіз (B).',
     'Остановитесь над меткой, снизьтесь и сбрасывайте посылку (B), только когда дрон неподвижен.'),
    ('The red volumes are closed air. Plan a way round them before you take off; cutting a corner costs more than it saves.',
     'Қызыл көлемдер - жабық әуе кеңістігі. Ұшар алдында оларды айналып өтетін жолды жоспарлаңыз; бұрышты қиып өту үнемдегеннен көбірек шығын әкеледі.',
     'Красные объёмы - закрытое воздушное пространство. Продумайте обход до взлёта; срезанный угол обойдётся дороже, чем сэкономит.'),
    ('A heavy drone drinks its battery. Fly the short way round, at a steady speed.',
     'Ауыр дрон батареяны тез тауысады. Қысқа айналма жолмен, бірқалыпты жылдамдықпен ұшыңыз.',
     'Тяжёлый дрон быстро сажает батарею. Летите коротким обходом с ровной скоростью.'),
    ('Plan the route before you take off: the shortest way through all the points.',
     'Ұшар алдында маршрутты жоспарлаңыз: барлық нүктелер арқылы өтетін ең қысқа жол.',
     'Спланируйте маршрут до взлёта: кратчайший путь через все точки.'),
]


def main():
    os.makedirs(OUT, exist_ok=True)
    rows = ['# Scenarios (EDU_PLAN section 7): written by Tools/Edu/make_scenarios.py. English is the key; Kazakh needs native review.']
    for number, (sid, kind, count, radius, height, spacing, night, title, briefing) in enumerate(SCENARIOS, 1):
        template = {'format': 1, 'id': sid, 'number': number, 'kind': kind, 'title': title[0], 'briefing': briefing[0],
                    'count': count, 'radius': radius, 'height': height, 'spacing': spacing}
        if night:
            template['night'] = True
        with open(os.path.join(OUT, sid + '.json'), 'w', encoding='utf-8', newline='\n') as f:
            json.dump(template, f, ensure_ascii=False, indent=2)
            f.write('\n')
        rows.append('\t'.join(title))
        rows.append('\t'.join(briefing))
    # A text another sheet already has (a score line shared with the training exercises) stays there.
    have = set()
    folder = os.path.dirname(SHEET)
    for name in os.listdir(folder):
        if name.endswith('.tsv') and name != os.path.basename(SHEET):
            with open(os.path.join(folder, name), encoding='utf-8') as f:
                for line in f:
                    if not line.startswith('#') and '\t' in line:
                        have.add(line.split('\t')[0])
    for text in TEXTS:
        if text[0] not in have:
            rows.append('\t'.join(text))
    for row in rows[1:]:
        assert row.count('\t') == 2 and '\n' not in row, row[:60]
    with open(SHEET, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(rows) + '\n')
    print('wrote', len(SCENARIOS), 'templates and', len(rows) - 1, 'texts')


if __name__ == '__main__':
    main()
