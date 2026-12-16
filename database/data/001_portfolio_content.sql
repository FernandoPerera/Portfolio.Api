-- The real content of the portfolio. It can be run more than once.
-- It replaces the profile texts, the whole timeline and all the ways of working, including what was edited in the back office.
\set ON_ERROR_STOP on

START TRANSACTION;

INSERT INTO "Languages" ("LanguageCode", "Name") VALUES
    ('es', 'Español'),
    ('en', 'English')
ON CONFLICT DO NOTHING;

INSERT INTO "Profiles" ("Id", "Name", "Enterprise")
SELECT '11111111-1111-1111-1111-111111111111', 'Fernando Perera', 'Lean Mind'
WHERE NOT EXISTS (SELECT 1 FROM "Profiles");

UPDATE "Profiles" SET "Name" = 'Fernando Perera', "Enterprise" = 'Lean Mind';

INSERT INTO "ProfileTranslations" ("ProfileId", "LanguageCode", "Presentation", "Role")
SELECT p."Id", t.code, t.presentation, 'Software Crafter'
FROM "Profiles" p
CROSS JOIN (VALUES
    ('es', 'Soy una persona curiosa y me apasiona el desarrollo de software. A la hora de trabajar me apoyo en TDD, Extreme Programming y refactoring continuo, porque no me vale solo con que el código funcione, también quiero que sea limpio y que cualquiera del equipo pueda entenderlo y cambiarlo. Pero tan importante como el código es para mí la parte humana, porque la empatía, el buen ambiente y el sentido del humor son fundamentales para construir equipos cohesionados y sostenibles en el tiempo.

Además, me encanta ir a meetups, leer sobre tecnología y seguir aprendiendo junto a otras personas de la comunidad, debatiendo ideas y compartiendo experiencias.

Y ya cuando cierro el portátil, me vas a encontrar con videojuegos, series, anime o algún juego de mesa, aunque tampoco le digo que no a tomar algo con amigos y compañeros y echarnos unas risas 😄'),
    ('en', 'I am a curious person, passionate about software development. When I work I lean on TDD, Extreme Programming and continuous refactoring, because code that simply works is not enough for me, I also want it to be clean and easy for anyone in the team to understand and change. But the human side matters to me as much as the code, because empathy, a good atmosphere and a sense of humour are essential to build teams that are cohesive and sustainable over time.

On top of that, I love going to meetups, reading about tech and carrying on learning with other people in the community, debating ideas and sharing experiences.

And once I close the laptop, you will find me with video games, series, anime or a board game, although I will never say no to a drink with friends and colleagues and a few laughs 😄')
) AS t(code, presentation)
ON CONFLICT ("ProfileId", "LanguageCode")
DO UPDATE SET "Presentation" = EXCLUDED."Presentation", "Role" = EXCLUDED."Role";

DELETE FROM "TimelineEntries";

INSERT INTO "TimelineEntries" ("Id", "Organization", "Category", "StartDate", "EndDate", "Technologies") VALUES
    ('44444444-4444-4444-4444-444444444441', 'Lean Mind', 'work', '2025-02-01', NULL, ARRAY['C#', '.NET', 'Azure', 'CI/CD']),
    ('44444444-4444-4444-4444-444444444442', 'BITBOX S.L.', 'work', '2023-08-01', '2025-01-01', ARRAY['Java', 'Spring Boot', 'Spring Batch', 'React', 'TypeScript']),
    ('44444444-4444-4444-4444-444444444443', 'Lean Mind', 'work', '2023-03-01', '2023-05-01', ARRAY['TDD', 'Design patterns']),
    ('44444444-4444-4444-4444-444444444444', 'Salesianos', 'education', '2021-09-01', '2023-06-01', ARRAY[]::text[]);

INSERT INTO "TimelineEntryTranslations" ("EntryId", "LanguageCode", "Title", "Description") VALUES
    ('44444444-4444-4444-4444-444444444441', 'es', 'Desarrollador backend', 'Conocí Lean Mind haciendo aquí mis prácticas, y me encantaron su forma de trabajar y de tratar a las personas. En 2025 me incorporé al equipo.

Es una consultora que pone a las personas primero, donde se puede preguntar, equivocarse y aprender sin miedo. Aprendo muchísimo de mis compañeros y comparto con ellos una idea que he hecho muy mía, la de dejar siempre las cosas un poco mejor de como las encontramos.

Ahora estoy modernizando una plataforma legacy de facturación electrónica en .NET, C# y Azure. Es un trabajo que disfruto mucho, desde ir conociendo el sistema y pensar la estrategia hasta refactorizar paso a paso y ver cómo mejoran tanto el producto como el equipo. Viniendo de Java el salto fue pequeño, y C# trae de serie muchas cosas que, bien aprovechadas, aportan un montón de valor a un proyecto.'),
    ('44444444-4444-4444-4444-444444444441', 'en', 'Backend developer', 'I got to know Lean Mind doing my internship here, and I loved how they work and how they treat people. In 2025 I joined the team.

It is a consultancy that puts people first, a place where you can ask, make mistakes and learn without fear. I learn a huge amount from my colleagues, and with them I share an idea I have made very much my own, that of always leaving things a little better than we found them.

Right now I am modernising a legacy electronic invoicing platform in .NET, C# and Azure. It is work I really enjoy, from getting to know the system and thinking through the strategy to refactoring step by step and seeing both the product and the team get better. Coming from Java it was a small jump, and C# brings a lot out of the box that adds real value to a project when you make the most of it.'),
    ('44444444-4444-4444-4444-444444444442', 'es', 'Programador full stack', 'Mi primer trabajo de verdad, en productos para grandes clientes del sector retail. Montaba backoffices para analistas de datos, haciendo tanto el back como el front, y por detrás me peleaba con volúmenes enormes de datos construyendo ETLs con Spring Batch.

Si me quedo con algo es con haber intentado llevar las buenas prácticas a mi primer trabajo real, y con seguir puliéndolas día a día.'),
    ('44444444-4444-4444-4444-444444444442', 'en', 'Full stack developer', 'My first real job, working on products for large retail clients. I built back offices for data analysts, both the back end and the front end, and behind them I wrestled with huge volumes of data building ETLs with Spring Batch.

If I keep one thing from it, it is having tried to bring good practices into my first real job, and carrying on polishing them day by day.'),
    ('44444444-4444-4444-4444-444444444443', 'es', 'Desarrollador de software en prácticas', 'Aquí es donde empecé a picar código de verdad. Todavía estaba terminando DAM cuando entré tres meses en Lean Mind, de prácticas y en remoto.

Fue mi primer contacto con TDD y los patrones de diseño aplicados en serio, y me cambió bastante la forma de ver esto: no se trataba solo de que el código funcionase, sino de poder fiarte de él, entenderlo y cambiarlo después sin miedo.

Muchas de las cosas que hoy son mi día a día empezaron en esos tres meses.'),
    ('44444444-4444-4444-4444-444444444443', 'en', 'Software developer intern', 'This is where I really started writing code. I was still finishing DAM when I joined Lean Mind for three months, as a remote intern.

It was my first contact with TDD and design patterns applied for real, and it changed how I see all this quite a lot: it was not just about the code working, but about being able to trust it, understand it and change it later without fear.

Many of the things that are my everyday now started in those three months.'),
    ('44444444-4444-4444-4444-444444444444', 'es', 'Grado Superior en Desarrollo de Aplicaciones Multiplataforma', 'Todo esto empezó cuando estaba terminando bachillerato. Me empezó a interesar un montón este mundillo y, cuanto más lo miraba, más ganas tenía de meterme de lleno.

Así que decidí apostar por ello con DAM: quería dejar de verlo desde fuera y aprender a construir cosas yo mismo, programando.

Fueron dos años para coger la base, confirmar que esto era lo mío y llegar a mis primeras prácticas. Y hasta hoy.'),
    ('44444444-4444-4444-4444-444444444444', 'en', 'Higher Diploma in Multiplatform Application Development', 'All of this started when I was finishing secondary school. I got really interested in this world and, the more I looked at it, the more I wanted to jump right in.

So I decided to bet on it with DAM, a two-year programme in application development: I wanted to stop watching from the outside and learn to build things myself, by programming.

Those two years gave me the foundations, confirmed that this was my thing and took me to my first internship. And here I am.');

DELETE FROM "WaysOfWorking";

INSERT INTO "WaysOfWorking" ("Id", "Position", "Illustration") VALUES
    ('55555555-5555-5555-5555-555555555551', 1, 'plain-language'),
    ('55555555-5555-5555-5555-555555555552', 2, 'tested'),
    ('55555555-5555-5555-5555-555555555553', 3, 'extensible'),
    ('55555555-5555-5555-5555-555555555554', 4, 'fast-response');

INSERT INTO "WayOfWorkingTranslations" ("WayId", "LanguageCode", "Label", "Title", "Description", "Points") VALUES
    ('55555555-5555-5555-5555-555555555551', 'es', 'Negocio', 'Primero entiendo el problema',
        'Antes de decidir nada técnico quiero entender el contexto de negocio, para que lo que construimos responda a una necesidad real.',
        ARRAY['Hablamos de lo que necesitas', 'Debatimos las opciones en equipo', 'Decisiones técnicas con un porqué']),
    ('55555555-5555-5555-5555-555555555551', 'en', 'Business', 'I understand the problem first',
        'Before deciding anything technical I want to understand the business context, so that what we build answers a real need.',
        ARRAY['We talk about what you need', 'We debate the options as a team', 'Technical decisions with a reason']),
    ('55555555-5555-5555-5555-555555555552', 'es', 'Tests', 'Los tests son imprescindibles',
        'Da igual si el código lo escribo yo o lo hago con ayuda de la IA, para mí tiene que estar bien probado. Los tests son lo que me permite fiarme de lo que entrego y seguir cambiándolo con confianza.',
        ARRAY['Tests automáticos', 'Lo que escribe la IA también se prueba', 'Refactoring sin miedo']),
    ('55555555-5555-5555-5555-555555555552', 'en', 'Tests', 'Tests are a must',
        'Whether I write the code myself or with the help of AI, to me it has to be well tested. Tests are what lets me trust what I deliver and keep changing it with confidence.',
        ARRAY['Automated tests', 'What AI writes gets tested too', 'Refactoring without fear']),
    ('55555555-5555-5555-5555-555555555553', 'es', 'Craftsmanship', 'Código fácil de cambiar',
        'Busco software robusto, simple y legible, que pueda evolucionar sin convertirse en una carga técnica.',
        ARRAY['Código limpio y legible', 'Soluciones simples', 'Cualquiera del equipo puede continuarlo']),
    ('55555555-5555-5555-5555-555555555553', 'en', 'Craftsmanship', 'Code that is easy to change',
        'I aim for software that is robust, simple and readable, and that can evolve without becoming a technical burden.',
        ARRAY['Clean, readable code', 'Simple solutions', 'Anyone in the team can carry it on']),
    ('55555555-5555-5555-5555-555555555554', 'es', 'XP', 'Ciclos cortos de feedback',
        'Me apoyo en Extreme Programming y me gusta mucho trabajar en pair programming, porque dos cabezas piensan mejor que una y así evitamos los silos de conocimiento. Entregamos en pasos pequeños, enseñamos pronto lo que hay y corregimos el rumbo con lo que aprendemos.',
        ARRAY['Entregas pequeñas y frecuentes', 'Pair programming', 'Mejora continua']),
    ('55555555-5555-5555-5555-555555555554', 'en', 'XP', 'Short feedback cycles',
        'I lean on Extreme Programming and I really enjoy pair programming, because two heads think better than one and that way we avoid knowledge silos. We deliver in small steps, show what there is early and change course with what we learn.',
        ARRAY['Small, frequent deliveries', 'Pair programming', 'Continuous improvement']);

COMMIT;
