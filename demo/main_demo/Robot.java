import java.awt.AWTException;
import java.awt.Color;
import java.awt.GraphicsDevice;
import java.awt.GraphicsEnvironment;
import java.awt.MouseInfo;
import java.awt.Point;
import java.awt.Rectangle;
import java.awt.event.InputEvent;
import java.awt.image.BufferedImage;
import java.util.Optional;
import java.util.concurrent.TimeUnit;

/**
 * Presses the four rectangles of the diana window with the real mouse pointer, for core.cs
 *
 * <p>java Robot.java --check checks whether that is possible here, and java Robot.java 1234 does
 * it, where 1234 is the process id of diana; on Linux it needs X11 with XTEST
 */
class Robot {
  /**
   * As in diana_zgui's corner.rs: where a rectangle's top left corner is, counted from the red one,
   * and its color
   */
  enum Corner {
    TOP_LEFT("top left", 0, 0, 0xF38BA8),
    TOP_RIGHT("top right", 1032, 0, 0xA6E3A1),
    BOTTOM_LEFT("bottom left", 0, 548, 0x89B4FA),
    BOTTOM_RIGHT("bottom right", 1032, 548, 0xCBA6F7);

    final String words;
    final int x;
    final int y;
    final int color;

    Corner(String words, int x, int y, int color) {
      this.words = words;
      this.x = x;
      this.y = y;
      this.color = color;
    }
  }

  /** A press, and how many ms after the one before it; the first counts from when they are found */
  static class Due {
    final Corner corner;
    final int afterMs;

    Due(Corner corner, int afterMs) {
      this.corner = corner;
      this.afterMs = afterMs;
    }
  }

  static final Due[] PRESSES = {
    new Due(Corner.TOP_LEFT, 270),
    new Due(Corner.TOP_LEFT, 130),
    new Due(Corner.BOTTOM_RIGHT, 270),
    new Due(Corner.BOTTOM_RIGHT, 130),
  };

  static final int RECT_WIDTH = 60;
  static final int RECT_HEIGHT = 40;
  static final int BUTTON_DOWN_MS = 40;
  static final int LOOK_MS = 60;
  static final int WINDOW_WITHIN_MS = 20000;

  public static void main(String[] args) throws InterruptedException {
    java.awt.Robot robot = robot();
    if (args[0].equals("--check")) {
      return;
    }
    Point red = findRed(robot, Long.parseLong(args[0]));
    long last = System.nanoTime();
    say("they are in sight");
    Point pointer = MouseInfo.getPointerInfo().getLocation();
    for (int i = 0; i < PRESSES.length; i++) {
      last = press(robot, red, last, i + 1, PRESSES[i]);
    }
    robot.mouseMove(pointer.x, pointer.y);
  }

  static java.awt.Robot robot() {
    if (GraphicsEnvironment.isHeadless()) {
      throw fail("no display to show the windows on");
    }
    try {
      return new java.awt.Robot();
    } catch (AWTException e) {
      throw fail("cannot press with the mouse here: " + e.getMessage());
    }
  }

  /**
   * Waits for the diana window; returns where the top left corner of its red rectangle is
   *
   * <p>It looks for all four rectangles on the screen, as Java cannot ask where another program's
   * window is; so they all have to be in sight, on a display that is not scaled
   */
  static Point findRed(java.awt.Robot robot, long diana) throws InterruptedException {
    Rectangle screen = wholeScreen();
    long start = System.nanoTime();
    while (true) {
      if (!isRunning(diana)) {
        throw fail("the four rectangles were closed");
      }
      if (System.nanoTime() - start > TimeUnit.MILLISECONDS.toNanos(WINDOW_WITHIN_MS)) {
        throw fail("the four rectangles are not in sight");
      }
      BufferedImage image = robot.createScreenCapture(screen);
      int width = image.getWidth();
      int height = image.getHeight();
      int[] pixels = image.getRGB(0, 0, width, height, null, 0, width);
      for (int i = 0; i < pixels.length; i++) {
        if (allInSight(pixels, width, height, i % width, i / width)) {
          return new Point(screen.x + i % width, screen.y + i / width);
        }
      }
      Thread.sleep(10);
    }
  }

  /** One rectangle around all the screens */
  static Rectangle wholeScreen() {
    Rectangle whole = new Rectangle();
    GraphicsEnvironment environment = GraphicsEnvironment.getLocalGraphicsEnvironment();
    for (GraphicsDevice device : environment.getScreenDevices()) {
      Rectangle screen = device.getDefaultConfiguration().getBounds();
      whole = whole.isEmpty() ? screen : whole.union(screen);
    }
    return whole;
  }

  static boolean isRunning(long processId) {
    Optional<ProcessHandle> process = ProcessHandle.of(processId);
    return process.isPresent() && process.get().isAlive();
  }

  /** Whether all four are in the picture, when the red one's top left corner is here */
  static boolean allInSight(int[] pixels, int width, int height, int left, int top) {
    for (Corner corner : Corner.values()) {
      int x = left + corner.x;
      int y = top + corner.y;
      int right = x + RECT_WIDTH - 1;
      int bottom = y + RECT_HEIGHT - 1;
      if (right >= width
          || bottom >= height
          || (pixels[y * width + x] & 0xFFFFFF) != corner.color
          || (pixels[bottom * width + right] & 0xFFFFFF) != corner.color) {
        return false;
      }
    }
    return true;
  }

  /** Presses a rectangle, some ms after the last press; returns when it did */
  static long press(java.awt.Robot robot, Point red, long last, int number, Due due)
      throws InterruptedException {
    Corner corner = due.corner;
    int x = red.x + corner.x + RECT_WIDTH / 2;
    int y = red.y + corner.y + RECT_HEIGHT / 2;
    robot.mouseMove(x, y);
    // Another window may have come in front, and that one must not be pressed;
    // looking takes a moment, so it happens just before the press is due
    sleepUntil(last, due.afterMs - LOOK_MS);
    if (!robot.getPixelColor(x, y).equals(new Color(corner.color))) {
      throw fail("the " + corner.words + " rectangle is no longer in sight, so it was not pressed");
    }
    sleepUntil(last, due.afterMs);
    long now = System.nanoTime();
    robot.mousePress(InputEvent.BUTTON1_DOWN_MASK);
    sleepUntil(now, BUTTON_DOWN_MS);
    robot.mouseRelease(InputEvent.BUTTON1_DOWN_MASK);
    long afterMs = TimeUnit.NANOSECONDS.toMillis(now - last);
    say("press " + number + ", " + corner.words + ", after " + afterMs + " ms");
    return now;
  }

  static void sleepUntil(long since, int afterMs) throws InterruptedException {
    TimeUnit.NANOSECONDS.sleep(since + TimeUnit.MILLISECONDS.toNanos(afterMs) - System.nanoTime());
  }

  static void say(String message) {
    System.out.println("demo.cs: " + message);
  }

  /** Never returns; the exception is for the compiler, so callers can throw it */
  static RuntimeException fail(String message) {
    System.err.println("demo.cs: " + message);
    System.exit(1);
    return new IllegalStateException(message);
  }
}
