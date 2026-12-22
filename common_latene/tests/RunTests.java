package compiler;

import static org.junit.platform.engine.discovery.DiscoverySelectors.selectClass;

import java.io.PrintWriter;
import java.util.Arrays;
import org.junit.platform.launcher.core.LauncherDiscoveryRequestBuilder;
import org.junit.platform.launcher.core.LauncherFactory;
import org.junit.platform.launcher.listeners.SummaryGeneratingListener;

/** Runs the test classes it is given; exits with 1 when a test fails, or when there are none */
public final class RunTests {

  private RunTests() {}

  public static void main(String[] classes) {
    var request =
        LauncherDiscoveryRequestBuilder.request()
            .selectors(Arrays.stream(classes).map(name -> selectClass(name)).toList())
            .build();
    var listener = new SummaryGeneratingListener();
    LauncherFactory.create().execute(request, listener);

    var summary = listener.getSummary();
    boolean passed = summary.getTotalFailureCount() == 0 && summary.getTestsSucceededCount() > 0;
    if (!passed) {
      summary.printFailuresTo(new PrintWriter(System.err, true), 0);
    }
    System.out.println(
        summary.getTestsSucceededCount() + " of " + summary.getTestsFoundCount() + " tests passed");
    System.exit(passed ? 0 : 1);
  }
}
