export async function removeLegacyPush(): Promise<void> {
  if ("serviceWorker" in navigator) {
    const registrations = await navigator.serviceWorker.getRegistrations();
    const failures: unknown[] = [];

    for (const registration of registrations) {
      const workers = [registration.active, registration.waiting, registration.installing];
      if (!workers.some(worker => worker && new URL(worker.scriptURL).pathname === "/push-sw.js")) continue;

      try {
        const subscription = await registration.pushManager.getSubscription();
        if (subscription && !(await subscription.unsubscribe())) {
          failures.push(new Error("The legacy push subscription could not be removed."));
        }
      } catch (error) {
        failures.push(error);
      }

      try {
        await registration.unregister();
      } catch (error) {
        failures.push(error);
      }
    }

    if (failures.length > 0) {
      throw new AggregateError(failures, "The legacy push service worker could not be fully removed.");
    }
  }

  if ("caches" in window) await caches.delete("campus-push");
}
