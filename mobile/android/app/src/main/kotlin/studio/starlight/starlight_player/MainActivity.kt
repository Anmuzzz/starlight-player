package studio.starlight.starlight_player

import android.media.AudioManager
import android.media.AudioRecordingConfiguration
import android.os.Build
import android.os.Handler
import android.os.Looper
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.EventChannel

class MainActivity : FlutterActivity() {
    private var stopMonitoring: (() -> Unit)? = null

    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)
        val audio = getSystemService(AUDIO_SERVICE) as AudioManager
        EventChannel(flutterEngine.dartExecutor.binaryMessenger, "studio.starlight/recording")
            .setStreamHandler(object : EventChannel.StreamHandler {
                override fun onListen(arguments: Any?, events: EventChannel.EventSink) {
                    stopMonitoring?.invoke()
                    stopMonitoring = null
                    if (Build.VERSION.SDK_INT < 24) { events.success(false); return }
                    val callback = object : AudioManager.AudioRecordingCallback() {
                        override fun onRecordingConfigChanged(configs: MutableList<AudioRecordingConfiguration>) {
                            events.success(configs.isNotEmpty())
                        }
                    }
                    try {
                        audio.registerAudioRecordingCallback(callback, Handler(Looper.getMainLooper()))
                        stopMonitoring = { runCatching { audio.unregisterAudioRecordingCallback(callback) }; Unit }
                        events.success(audio.activeRecordingConfigurations.isNotEmpty())
                    } catch (_: SecurityException) { events.success(false) }
                }
                override fun onCancel(arguments: Any?) {
                    stopMonitoring?.invoke()
                    stopMonitoring = null
                }
            })
    }

    override fun cleanUpFlutterEngine(flutterEngine: FlutterEngine) {
        stopMonitoring?.invoke()
        stopMonitoring = null
        super.cleanUpFlutterEngine(flutterEngine)
    }
}
