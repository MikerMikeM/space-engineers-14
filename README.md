<div class="header" align="center">
<img alt="Space Station 14" width="880" height="300" src="https://github.com/user-attachments/assets/c7842b60-b584-4ffa-a5be-5bac32f801bd">
</div>

Space Station 14 это ремейк SS13, который работает на собственном движке [Robust Toolbox](https://github.com/space-wizards/RobustToolbox), написанном на C#.

Это репозиторий русскоязычного проекта Space Station 14, предназначенный для серверов Vanguard и Stellarium. Данная сборка является гибридной и содержит режим "Фронтир", а также режим "Авангард". Более подробную информацию вы сможете найти на нашем Discord-сервере.

## Ссылки

[Наш Discord](https://недампока) | [Наша Вики](https://wiki.spacevanguard.xyz/) | [Steam](https://store.steampowered.com/app/1255460/Space_Station_14/) | [Основной репозиторий](https://github.com/space-wizards/space-station-14)

## Контрибуция

Вы можете принять участие в проекте как независимый контрибьютор, либо же вступить в команду разработчиков проекта. Все разработки контрибьюторов специально для Space Engineers 14 распространяются под лицензией MPL-2.0, однако, мы не запрещаем использование файлов иных проектов, если они совместимы с лицензией нашего проекта. В случае нарушения лицензии ответственность переходит на контрибьютора, который не уделил проверке должного времени.

Также, если вы обнаружили баг, вы можете написать Issue на этом же репозитории Github, либо же перейти на наш Discord-сервер и заполнить сокращённую анкету.

Также, рекомендуем прочесть:
- [Официальная документация SS14](https://docs.spacestation14.io/)
- [Robust Generic Attribution](https://docs.spacestation14.com/en/specifications/robust-generic-attribution.html)
- [Robust Station Image](https://docs.spacestation14.com/en/specifications/robust-station-image.html)

## Политика к коду сгенерированным ИИ
Мы поддерживаем использование нейросетевого контента для автоматизации или упрощения работы, однако:
- Мы НЕ поддерживаем использование сгенерированных изображений, аудио и любого некачественного контента
- Мы НЕ принимаем код, который не был проверен должным образом и содержит явные неточности, что, в том числе, касается сгенерированного кода

## Сборка

1. Склонируйте этот репозиторий:
```shell
git clone https://github.com/space-syndicate/space-station-14.git
```
2. Запустите `RUN_THIS.py` для инициализации подмодулей и скачивания движка:
```shell
cd space-station-14
python RUN_THIS.py
```
3. Скомпилируйте проект используя `dotnet build`


## Лицензия

Код репозитория Space Engineers 14 лицензирован под [MPL-2.0](https://mozilla.org/MPL/2.0/).

Большинство ассетов лицензированы под [CC-BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), если не указано иное. Ассеты имеют свою лицензию и авторские права в файле метаданных. [Пример](https://github.com/space-syndicate/space-station-14/blob/master/Resources/Textures/Objects/Tools/crowbar.rsi/meta.json).

Обратите внимание, что некоторые ассеты лицензированы на некоммерческой основе [CC-BY-NC-SA 3.0](https://creativecommons.org/licenses/by-nc-sa/3.0/) или аналогичной некоммерческой лицензией, и их необходимо удалить, если вы хотите использовать этот проект в коммерческих целях.
