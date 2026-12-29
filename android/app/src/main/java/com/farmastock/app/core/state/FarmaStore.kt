package com.farmastock.app.core.state

import androidx.compose.runtime.*
import com.farmastock.app.core.network.*
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.launch
import org.json.JSONObject

class FarmaStore(private val api: FarmaApi = FarmaApi()) {
    var user by mutableStateOf<JSONObject?>(null)
        private set
    val manager get() = (user?.num("rol_id") ?: 0) in listOf(1, 2)
    val admin get() = user?.num("rol_id") == 1
    var busy by mutableStateOf(false)
        private set
    var error by mutableStateOf("")
    var notice by mutableStateOf("")
    var stock by mutableStateOf<List<JSONObject>>(emptyList())
    var medicines by mutableStateOf<List<JSONObject>>(emptyList())
    var lots by mutableStateOf<List<JSONObject>>(emptyList())
    var categories by mutableStateOf<List<JSONObject>>(emptyList())
    var suppliers by mutableStateOf<List<JSONObject>>(emptyList())
    var users by mutableStateOf<List<JSONObject>>(emptyList())
    var roles by mutableStateOf<List<JSONObject>>(emptyList())
    var movements by mutableStateOf<List<JSONObject>>(emptyList())
    var alerts by mutableStateOf(JSONObject())
    var historyFilter by mutableStateOf<Int?>(null)
    var moreMovements by mutableStateOf(false)
    var alertDays by mutableIntStateOf(30)

    fun run(scope: CoroutineScope, block: suspend () -> Unit) {
        if (busy) return
        busy = true; error = ""; notice = ""
        scope.launch {
            try { block() }
            catch(e: CancellationException) { throw e }
            catch(e: ApiError) {
                if (e.status == 401 && user != null) logout()
                error = e.message ?: "No se pudo completar la solicitud"
            }
            catch(e: Exception) {
                error = if (e is java.io.IOException) "No se pudo conectar con el servidor. Verifica la dirección y /api/health." else (e.message ?: "Error de comunicación")
            } finally { busy = false }
        }
    }
    suspend fun login(server: String, email: String, password: String) {
        api.configure(server)
        val response = api.request("POST","/auth/login",json("correo" to email.trim(),"password" to password)) as JSONObject
        api.token = response.getString("token")
        user = response.getJSONObject("usuario")
        refresh()
    }
    suspend fun refresh() {
        stock = api.array("/inventario")
        medicines = api.array("/medicamentos")
        lots = api.array("/lotes")
        categories = api.array("/categorias")
        suppliers = api.array("/proveedores")
        loadHistory(historyFilter)
        loadAlerts(alertDays)
        if (admin) {
            roles = api.array("/roles")
            users = api.array("/usuarios")
        } else { roles = emptyList(); users = emptyList() }
        user = api.obj("/auth/me")
    }
    suspend fun loadHistory(medicineId: Int? = null, append: Boolean = false) {
        val query = mutableListOf<String>()
        if (medicineId != null) query += "medicamento_id=$medicineId"
        if (append) movements.lastOrNull()?.let { query += "antes_de=${it.num("id")}" }
        val path = "/movimientos" + if (query.isEmpty()) "" else "?" + query.joinToString("&")
        val result = api.array(path)
        historyFilter = medicineId
        movements = if (append) movements + result else result
        moreMovements = result.size == 100
    }
    suspend fun loadAlerts(days: Int) {
        alerts = api.obj("/alertas?dias=$days")
        alertDays = days
    }
    suspend fun mutate(method: String, path: String, body: JSONObject, onSaved: () -> Unit) {
        api.request(method, path, body)
        onSaved()
        notice = "Operación registrada"
        // Si la escritura fue confirmada, cerrar antes de actualizar para no repetirla por error.
        refresh()
    }
    suspend fun password(current: String, next: String) {
        api.request("PUT","/auth/password",json("actual" to current,"nueva" to next))
        logout()
        notice = "Contraseña actualizada. Inicia sesión nuevamente."
    }
    fun logout() {
        api.token = null; user = null
        stock=emptyList(); medicines=emptyList(); lots=emptyList(); categories=emptyList()
        suppliers=emptyList(); users=emptyList(); roles=emptyList(); movements=emptyList()
        alerts=JSONObject(); historyFilter=null; moreMovements=false; error=""; notice=""
    }
}
