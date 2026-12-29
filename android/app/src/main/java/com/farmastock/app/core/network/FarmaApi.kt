package com.farmastock.app.core.network

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONObject
import org.json.JSONTokener
import java.net.HttpURLConnection
import java.net.URL

class ApiError(val status: Int, message: String) : Exception(message)

class FarmaApi {
    var baseUrl = "http://10.0.2.2:3000/api"
        private set
    @Volatile var token: String? = null

    fun configure(url: String) {
        val normalized = url.trim().trimEnd('/')
        require(normalized.startsWith("https://") || normalized.startsWith("http://")) {
            "Escribe una dirección http:// o https:// válida"
        }
        val parsed = URL(normalized)
        require(parsed.host.isNotBlank() && parsed.userInfo == null && parsed.query == null && parsed.ref == null) {
            "Dirección de servidor inválida"
        }
        baseUrl = if (normalized.endsWith("/api")) normalized else "$normalized/api"
        token = null
    }

    suspend fun request(method: String, path: String, body: JSONObject? = null): Any? =
        withContext(Dispatchers.IO) {
            val connection = URL(baseUrl + path).openConnection() as HttpURLConnection
            try {
                connection.requestMethod = method
                connection.connectTimeout = 7000
                connection.readTimeout = 18000
                connection.instanceFollowRedirects = false
                connection.setRequestProperty("Accept", "application/json")
                token?.let { connection.setRequestProperty("Authorization", "Bearer $it") }
                if (body != null) {
                    connection.doOutput = true
                    connection.setRequestProperty("Content-Type", "application/json; charset=UTF-8")
                    connection.outputStream.use { it.write(body.toString().toByteArray(Charsets.UTF_8)) }
                }
                val status = connection.responseCode
                val stream = if (status in 200..299) connection.inputStream else connection.errorStream
                val raw = stream?.bufferedReader(Charsets.UTF_8)?.use { it.readText() }.orEmpty()
                if (status !in 200..299) {
                    val error = runCatching { JSONObject(raw) }.getOrNull()
                    val fields = error?.optJSONArray("campos")?.let { a ->
                        (0 until a.length()).mapNotNull { a.optJSONObject(it)?.optString("campo") }
                    }.orEmpty()
                    val reason = error?.optString("error")?.takeIf { it.isNotBlank() } ?: "Error HTTP $status"
                    throw ApiError(status, if (fields.isEmpty()) reason else "$reason: ${fields.joinToString()}")
                }
                if (raw.isBlank()) null else JSONTokener(raw).nextValue()
            } finally { connection.disconnect() }
        }

    suspend fun array(path: String): List<JSONObject> = (request("GET", path) as JSONArray).objects()
    suspend fun obj(path: String): JSONObject = request("GET", path) as JSONObject
}

fun JSONArray.objects(): List<JSONObject> = (0 until length()).mapNotNull { optJSONObject(it) }
fun JSONObject.str(key: String): String =
    if (isNull(key)) "" else optString(key, "")
fun JSONObject.num(key: String): Int = optInt(key, 0)
fun JSONObject.active(): Boolean = optBoolean("activo", optInt("activo", 0) == 1)
fun json(vararg fields: Pair<String, Any?>): JSONObject = JSONObject().apply {
    fields.forEach { (k, v) -> put(k, v ?: JSONObject.NULL) }
}
