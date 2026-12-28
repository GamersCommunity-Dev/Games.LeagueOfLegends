import { Injectable } from "@angular/core";
import { ScrimRequestCreateRequestDto } from "@features/scrims/dto/scrim-request-create-request.dto";
import { ScrimRequestReviewRequestDto } from "@features/scrims/dto/scrim-request-review-request.dto";
import { ScrimTargetDto } from "@features/scrims/dto/scrim-target.dto";
import { Scrim } from "@features/scrims/models/scrim.model";
import { BaseService } from "@shared/services/base.service";
import { Observable } from "rxjs";

/** Match requests. Every call answers with the scrim as it stands afterwards. */
@Injectable()
export class ScrimRequestsService extends BaseService {
    public constructor() {
        super("/leagueoflegends/ScrimRequests");
    }

    public create(request: ScrimRequestCreateRequestDto): Observable<Scrim> {
        return this.post(Scrim, "actions/Create", request);
    }

    public review(request: ScrimRequestReviewRequestDto): Observable<Scrim> {
        return this.post(Scrim, "actions/Review", request);
    }

    public remove(request: ScrimTargetDto): Observable<Scrim> {
        return this.post(Scrim, "actions/Delete", request);
    }
}
