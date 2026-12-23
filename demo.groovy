import groovy.io.FileType
import groovy.transform.CompileStatic
import groovy.transform.Field
import java.awt.AWTException
import java.awt.Color
import java.awt.GraphicsEnvironment
import java.awt.MouseInfo
import java.awt.Point
import java.awt.Rectangle
import java.awt.Robot
import java.awt.event.InputEvent
import java.security.MessageDigest

/* Builds Diana from scratch and shows it, run with python3 demo.py:
 * 1. cleans up everything generated from the .g4, .diana and .luna files
 * 2. formats the Java and the Rust
 * 3. builds and tests the translators, translates every module to Rust, compiles the programs
 *    and runs what they expect to fail
 * 4. runs the demo: the gfx slideshow, four presses on the note's rectangles, the rhythms music
 *
 * It presses with the real mouse pointer, so leave the mouse alone while the four rectangles show
 */

/** The four rectangles of the diana window, as in diana_zgui's corners.rs:
 * where each one's top left corner is, counted from the red one, and its color */
@Field final Map<String, List> CORNERS = [
  'top left'    : [0, 0, 0xF38BA8],
  'top right'   : [1032, 0, 0xA6E3A1],
  'bottom left' : [0, 548, 0x89B4FA],
  'bottom right': [1032, 548, 0xCBA6F7],
]
@Field final int RECT_WIDTH = 60
@Field final int RECT_HEIGHT = 40

/** Each press, and how many ms after the one before it; the first counts from the window */
@Field final List<List> PRESSES = [
  ['top left', 270],
  ['top left', 130],
  ['bottom right', 270],
  ['bottom right', 130],
]
@Field final int BUTTON_DOWN_MS = 40
@Field final int LOOK_MS = 60
@Field final int MUSIC_AFTER_MS = 1800
@Field final int CLOSE_AFTER_MS = 4750
@Field final int WINDOW_WITHIN_MS = 20_000

@Field final File ROOT =
    new File(getClass().protectionDomain.codeSource.location.toURI()).parentFile
@Field final List<String> LANGUAGES = ['diana', 'luna']
@Field final File ANTLR = new File(ROOT, 'tools/antlr-4.13.2-complete.jar')
@Field final File FORMATTER = new File(ROOT, 'tools/google-java-format-2.0.0-all-deps.jar')
/** The generated lexers and parsers, and all the compiled Java */
@Field final File JAVA_BUILD = new File(ROOT, 'target/java')
@Field final List<File> JAVA_SOURCES = javaFolders('java')
/** The tests of the translators, run by common_latene/tests/RunTests.java with Groovy's own JUnit */
@Field final List<File> JAVA_TESTS = javaFolders('tests')
@Field final File GROOVY_JARS =
    new File(GroovySystem.protectionDomain.codeSource.location.toURI()).parentFile
/** The Rust written by hand */
@Field final List<File> RUST_SOURCES =
    [new File(ROOT, 'common_latene/rust'), new File(ROOT, 'luna_latene/tests')]

@Field final List<Process> started = [].asSynchronized()
@Field Robot robot

// What the demo needs is looked at first, before anything is deleted
[ANTLR, FORMATTER].each { if (!it.file) fail("missing $it (it is git-ignored; download it first)") }
robot = newRobot()
addShutdownHook { started.findAll { it.alive }*.destroy() }

say 'cleaning up what is generated'
clean()

say 'formatting the Java and the Rust'
format()

say 'building the translators'
buildTranslators()

say 'testing the translators'
testTranslators()

say 'translating the modules'
LANGUAGES.each { translateModules(it) }

say 'compiling the programs'
exec('cargo', 'build', '--quiet', '--bins')

say 'running what the programs expect to fail'
exec('cargo', 'test', '--quiet', '--package', 'diana_generated', '--lib')

say 'the gfx slides'
def gfx = start('gfx')
if (gfx.waitFor()) fail('gfx failed')

say 'the four rectangles'
def picker = start('diana')
long pressed = pressCorners(picker)

sleepUntil(pressed, MUSIC_AFTER_MS)
say 'the music of rhythms.luna'
picker.destroy()
long finished = playRhythms()

sleepUntil(finished, CLOSE_AFTER_MS)
say 'done'
System.exit(0)

/** A language's own folder, such as diana_latene */
File home(String language) {
  new File(ROOT, "${language}_latene")
}

/** The folders with this name of what the languages share and of each language */
List<File> javaFolders(String name) {
  [new File(ROOT, "common_latene/$name")] + LANGUAGES.collect { new File(home(it), name) }
}

/** The folder a language's modules are translated into */
File crate(String language) {
  new File(home(language), 'generated/src')
}

/** Deletes the Java build and every translated .rs file; anything else, such as the .gitignore
 * next to those and what cargo has compiled, is kept */
void clean() {
  JAVA_BUILD.deleteDir()
  LANGUAGES.each { language ->
    crate(language).mkdirs()
    crate(language).listFiles().findAll { it.name.endsWith('.rs') }*.delete()
  }
}

void format() {
  exec(jdkTool('java'), '-jar', FORMATTER, '--replace',
      *(JAVA_SOURCES + JAVA_TESTS).collectMany { files(it, '.java') })
  exec('rustfmt', '--edition', '2024', *RUST_SOURCES.collectMany { files(it, '.rs') })
}

/** Each language's lexer and parser, generated into its own Java package and compiled together
 * with the Java in JAVA_SOURCES */
void buildTranslators() {
  for (language in LANGUAGES) {
    def out = new File(JAVA_BUILD, "gen/$language")
    out.mkdirs()
    // The lexer comes before its parser, which reads its tokens from <Name>Lexer.tokens
    def grammars = ['Lexer', 'Parser'].collect {
      new File(home(language), "g4/${language.capitalize()}${it}.g4")
    }
    exec(jdkTool('java'), '-jar', ANTLR, '-visitor', '-no-listener', '-Xexact-output-dir',
        '-package', language, '-o', out, '-lib', out, *grammars)
  }
  exec(jdkTool('javac'), '-cp', ANTLR, '-d', new File(JAVA_BUILD, 'classes'),
      *files(new File(JAVA_BUILD, 'gen'), '.java'),
      *JAVA_SOURCES.collectMany { files(it, '.java') })
}

void testTranslators() {
  def classes = new File(JAVA_BUILD, 'test_classes')
  def classpath = [new File(JAVA_BUILD, 'classes'), classes, ANTLR, "$GROOVY_JARS/*"]
      .join(File.pathSeparator)
  // JUnit's own classes name annotations that Groovy does not come with, which -nowarn is for
  exec(jdkTool('javac'), '-nowarn', '-cp', classpath, '-d', classes,
      *JAVA_TESTS.collectMany { files(it, '.java') })
  exec(jdkTool('java'), '-cp', classpath, 'compiler.RunTests',
      *LANGUAGES.collect { "${it}.${it.capitalize()}Test" })
}

/** Every module of the language becomes <name>.rs in its crate, plus a lib.rs listing them;
 * on a mistake in a module, its Main reports it and exits
 *
 * modules.sha256 gets each file's fingerprint, so git shows when a translation has changed;
 * those are taken before rustfmt, so a newer nightly rustfmt does not change them */
void translateModules(String language) {
  def main = new URLClassLoader(
      [new File(JAVA_BUILD, 'classes'), ANTLR].collect { it.toURI().toURL() } as URL[],
      ClassLoader.platformClassLoader).loadClass("${language}.Main").getMethod('main', String[])
  def names = files(new File(home(language), 'modules'), ".$language").collect { src ->
    def name = src.name - ".$language"
    String[] args = ['--module', src.path, new File(crate(language), "${name}.rs").path]
    main.invoke(null, [args] as Object[])
    name
  }
  new File(crate(language), 'lib.rs').setText('// Generated by demo.py, do not edit\n\n'
      + names.sort().collect { "pub mod $it;\n" }.join(), 'UTF-8')

  def rust = files(crate(language), '.rs')
  def hashes = new File(home(language), 'modules.sha256')
  def before = hashes.exists() ? hashes.getText('UTF-8') : ''
  // sha256sum lines: "<hash>  <file>"
  def after = rust.collect { "${sha256(it)}  ${it.name}\n" }.join()
  if (after != before) {
    hashes.setText(after, 'UTF-8')
    say "the Rust from $language has changed, see git diff ${home(language).name}/modules.sha256"
  }
  exec('rustfmt', '--edition', '2024', *rust)
}

/** Presses with the mouse and looks at the screen; on Linux that takes X11 with XTEST */
Robot newRobot() {
  if (GraphicsEnvironment.headless) fail('no display to show the windows on')
  try {
    return new Robot()
  } catch (AWTException e) {
    fail("cannot press with the mouse here: ${e.message}")
  }
}

/** Presses every one of PRESSES; returns when the last one was */
long pressCorners(Process picker) {
  def red = findRed(picker)
  long last = System.nanoTime()
  say 'they are in sight'
  def pointer = MouseInfo.pointerInfo.location
  PRESSES.eachWithIndex { press, index ->
    def (name, afterMs) = press
    def (x, y, color) = CORNERS[name]
    def target = new Point((int) (red.x + x + RECT_WIDTH / 2), (int) (red.y + y + RECT_HEIGHT / 2))
    robot.mouseMove(target.x as int, target.y as int)
    // Another window may have come in front, and that one must not be pressed;
    // looking takes a moment, so it happens just before the press is due
    sleepUntil(last, afterMs - LOOK_MS)
    if (robot.getPixelColor(target.x as int, target.y as int) != new Color(color)) {
      fail("the $name rectangle is no longer in sight, so it was not pressed")
    }
    sleepUntil(last, afterMs)
    long now = System.nanoTime()
    robot.mousePress(InputEvent.BUTTON1_DOWN_MASK)
    sleepUntil(now, BUTTON_DOWN_MS)
    robot.mouseRelease(InputEvent.BUTTON1_DOWN_MASK)
    say "press ${index + 1}, $name, after ${(now - last).intdiv(1_000_000)} ms"
    last = now
  }
  robot.mouseMove(pointer.x as int, pointer.y as int)
  last
}

/** Waits for the diana window; returns where the top left corner of its red rectangle is
 *
 * It looks for all four rectangles on the screen, as Java cannot ask where another program's
 * window is; so they all have to be in sight, on a display that is not scaled */
Point findRed(Process picker) {
  def screen = GraphicsEnvironment.localGraphicsEnvironment.screenDevices
      .collect { it.defaultConfiguration.bounds }
      .inject(new Rectangle()) { all, one -> all.union(one) }
  def corners = CORNERS.values().collect { it as int[] }
  long start = System.nanoTime()
  while (System.nanoTime() - start < WINDOW_WITHIN_MS * 1_000_000L) {
    if (!picker.alive) fail('the four rectangles were closed')
    def image = robot.createScreenCapture(screen)
    int[] pixels = image.getRGB(0, 0, image.width, image.height, null, 0, image.width)
    def found = redIn(pixels, image.width, image.height, corners)
    if (found) return new Point((int) (screen.x + found.x), (int) (screen.y + found.y))
    sleep(10)
  }
  fail('the four rectangles are not in sight')
}

/** The top left corner of the red rectangle, when all four are in the picture */
@CompileStatic
Point redIn(int[] pixels, int width, int height, List<int[]> corners) {
  int red = corners[0][2]
  for (int i = 0; i < pixels.length; i++) {
    if ((pixels[i] & 0xFFFFFF) != red) continue
    int left = i % width, top = i.intdiv(width) as int
    if (corners.every { int[] corner ->
      int x = left + corner[0], y = top + corner[1]
      int right = x + RECT_WIDTH - 1, bottom = y + RECT_HEIGHT - 1
      right < width && bottom < height &&
          (pixels[y * width + x] & 0xFFFFFF) == corner[2] &&
          (pixels[bottom * width + right] & 0xFFFFFF) == corner[2]
    }) return new Point(left, top)
  }
  null
}

/** Shows and plays rhythms.luna, and leaves its window open;
 * returns when the last note ended, which the program logs */
long playRhythms() {
  def log = start('rhythms').errorStream.newReader()
  for (String line = log.readLine(); line != null; line = log.readLine()) {
    System.err.println(line)
    if (line.contains(': finished all ')) return System.nanoTime()
  }
  fail('rhythms was closed before its last note')
}

/** Starts one of Diana's programs; it is stopped when this script ends */
Process start(String program) {
  def exe = System.getProperty('os.name').startsWith('Windows') ? '.exe' : ''
  def builder = command(new File(ROOT, "target/debug/$program$exe")).inheritIO()
  if (program == 'rhythms') builder.redirectError(ProcessBuilder.Redirect.PIPE)
  // Whatever RUST_LOG the user has set, playRhythms needs this log
  builder.environment().RUST_LOG = 'warn,diana=debug'
  def process = builder.start()
  started << process
  process
}

List<File> files(File folder, String suffix) {
  def found = []
  if (folder.directory) {
    folder.eachFileRecurse(FileType.FILES) { if (it.name.endsWith(suffix)) found << it }
  }
  if (!found) fail("no *$suffix files under $folder")
  found.sort()
}

String sha256(File file) {
  MessageDigest.getInstance('SHA-256').digest(file.bytes).encodeHex().toString()
}

/** A tool of the JDK this script runs on, such as java or javac */
String jdkTool(String name) {
  new File(System.getProperty('java.home'), "bin/$name").path
}

ProcessBuilder command(Object... parts) {
  new ProcessBuilder(parts*.toString()).directory(ROOT)
}

/** Runs a command; on failure, exits with its exit code */
void exec(Object... parts) {
  int code
  try {
    code = command(parts).inheritIO().start().waitFor()
  } catch (IOException e) {
    fail("cannot run ${parts[0]}: ${e.message}")
  }
  if (code) System.exit(code)
}

void sleepUntil(long since, int afterMs) {
  long left = since + afterMs * 1_000_000L - System.nanoTime()
  if (left > 0) Thread.sleep(left.intdiv(1_000_000) as long, (left % 1_000_000) as int)
}

void say(String message) {
  println "demo.py: $message"
}

void fail(String message) {
  System.err.println("demo.py: $message")
  System.exit(1)
}
