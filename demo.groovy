import groovy.transform.CompileStatic
import groovy.transform.Field
import java.awt.Color
import java.awt.GraphicsEnvironment
import java.awt.MouseInfo
import java.awt.Point
import java.awt.Rectangle
import java.awt.Robot
import java.awt.event.InputEvent

/* A hands-free tour of Diana, run with python3 demo.py:
 * the gfx slideshow, four presses in the coin toss's tails window, then the rhythms music
 *
 * It presses with the real mouse pointer, so leave the mouse alone while the four rectangles show
 */

/** The four rectangles of the tails window, as in diana_zgui's corners.rs:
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
@Field final List<Process> started = [].asSynchronized()

if (GraphicsEnvironment.headless) fail('no display to show the windows on')
addShutdownHook { started.findAll { it.alive }*.destroy() }

say 'building'
def build = new ProcessBuilder('cargo', 'build', '--quiet', '--bins').directory(ROOT).inheritIO()
if (build.start().waitFor()) fail('the build failed')

say 'the gfx slides'
def gfx = start('gfx')
if (gfx.waitFor()) fail('gfx failed')

say 'the four rectangles'
def picker = start('diana', 'tails')
long pressed = pressCorners(picker)

sleepUntil(pressed, MUSIC_AFTER_MS)
say 'the music of rhythms.luna'
picker.destroy()
long finished = playRhythms()

sleepUntil(finished, CLOSE_AFTER_MS)
say 'done'
System.exit(0)

/** Presses every one of PRESSES; returns when the last one was */
long pressCorners(Process picker) {
  def robot = new Robot()
  def red = findRed(robot, picker)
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

/** Waits for the tails window; returns where the top left corner of its red rectangle is
 *
 * It looks for all four rectangles on the screen, as Java cannot ask where another program's
 * window is; so they all have to be in sight, on a display that is not scaled */
Point findRed(Robot robot, Process picker) {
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
Process start(String program, String... args) {
  def exe = System.getProperty('os.name').startsWith('Windows') ? '.exe' : ''
  def builder = new ProcessBuilder([new File(ROOT, "target/debug/$program$exe").path, *args])
      .directory(ROOT).inheritIO()
  if (program == 'rhythms') builder.redirectError(ProcessBuilder.Redirect.PIPE)
  // Whatever RUST_LOG the user has set, playRhythms needs this log
  builder.environment().RUST_LOG = 'warn,diana=debug'
  def process = builder.start()
  started << process
  process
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
